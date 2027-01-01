' Version Uploaded of Wardrobe 3.2.0
Imports System.ComponentModel
Imports System.Diagnostics.Eventing.Reader
Imports System.Globalization
Imports System.IO
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports MaterialLib
Imports NiflySharp
Imports NiflySharp.Blocks
Imports OpenTK.Graphics.OpenGL.GL
Imports OpenTK.Mathematics
Public Class Editor_Form
    Public Property SavedTargetProject As Boolean = False
    Public Property WroteFilesToDisk As Boolean = False
    ''' <summary>E8 (23-dic): las claves de los materiales que «Mat Save» y «Save as» escribieron en esta sesion. Las lee Open_Editor al cerrar: los
    ''' otros proyectos cargados que los usan se releen.</summary>
    Friend ReadOnly MaterialesGuardados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

    Private _OriginalSlider As SliderSet_Class = Nothing
    ''' <summary>ModelSpaceNormals of each shape's material when the project was opened: what Save compares with to warn.</summary>
    Private _msnAlAbrir As New Dictionary(Of Shape_class, Boolean?)
    Private Last_BMP_Name As String = ""
    Private Last_BMP As Bitmap = Nothing
    Public Property Selected_Slider As SliderSet_Class = Nothing
    Public Selected_Shape As Shape_class = Nothing
    Public Selected_Material As FO4UnifiedMaterial_Class = Nothing
    'Public Event Render_By_Edit(seleccionado As SliderSet_Class, force As Boolean)
    Public Event Edit_Begun()
    Public Event Edit_Ended()
    Public Grabable As Boolean = True
    Private _Editando As Boolean = False
    ''' <summary>E10 (23-dic): los bloques de la shape elegida como estaban al elegirla, tras un «Mat Save» o tras un cambio de bloque (Convert, Make
    ''' hidden / renderable): lo que Cancel repone. La transparencia la repone toda relectura del material (Lee_Comboselected_Material).</summary>
    Private _bloquesAnotados As Nifcontent_Class_Manolo.BloquesAnotados = Nothing
    ''' <summary>E3 (23-dic): los bloques que ya tuvieron color de un tipo de tinte: no se les pone el gris inicial (<see cref="PonerTinteInicial"/>).</summary>
    Private ReadOnly _conTinte As New HashSet(Of (Bloque As BSLightingShaderProperty, Tipo As NiflySharp.Enums.BSLightingShaderType))
    ''' <summary>24-dic: los flags que cada bloque de Skyrim tenia al dejar cada tipo: volver a ese tipo le devuelve su marca (EscribirTipoEnBloque).</summary>
    Private ReadOnly _flagsPorTipo As New Dictionary(Of (Bloque As BSLightingShaderProperty, Tipo As NiflySharp.Enums.BSLightingShaderType), ULong)
    Private _SuppressTrackbarEvent As Boolean = False
    ''' <summary>Material sin cambios pendientes. UNA sola sede: la leen <see cref="Iniciado_Edit"/> y el
    ''' enablement de los botones Convert / Make helper de la pestana Tools.
    ''' <para>⛔ NO duplicar la expresion en cada sitio: es el predicado que gobierna Save/SaveAs del
    ''' material y el candado de ComboBoxShapes; tres copias envejecen distinto.</para>
    ''' <para>⛔ Con Selected_Shape nulo devuelve <b>False</b>, no True: autoriza operaciones
    ''' DESTRUCTIVAS, asi que la polaridad segura es negar. Y NO absorbe el nulo de Iniciado_Edit, donde
    ''' el desreferenciado sin guard es intencional y debe seguir fallando ruidoso.</para></summary>
    Private ReadOnly Property MaterialLimpio As Boolean
        Get
            If Selected_Shape Is Nothing Then Return False
            Dim rm = Selected_Shape.RelatedMaterial
            Return rm Is Nothing OrElse rm.material Is Nothing OrElse Not rm.material.IsMaterialFileDirty()
        End Get
    End Property

    ''' <summary>The project changed: every gesture that changes what Save writes comes here. Showing it - opening it, choosing a shape or a zap, reading the
    ''' material of the shape - changes nothing and does not (<see cref="ActualizarBotonesDeEdicion"/>).</summary>
    Private Sub Iniciado_Edit()
        If _Editando = False Then
            _Editando = True
            RaiseEvent Edit_Begun()
        End If
        ActualizarBotonesDeEdicion()
    End Sub

    ''' <summary>Which buttons are on, for the project (edited or not) and the material of the chosen shape (changed since it was read or not).</summary>
    Private Sub ActualizarBotonesDeEdicion()
        ' Dirty tracking: the wrapper takes a Clone snapshot at every Load/Save (ClearDirty)
        ' and IsDirty() diffs current state vs snapshot via GetDifferences (which respects
        ' AreEquivalentGrayscaleScale tolerance for slot-equivalent palette scales). Net-zero
        ' round-trips report clean. AreEqualTo stays alive for cross-instance diffing
        ' (FaceGenComparator); this path just consumes the same machinery against a fresh
        ' snapshot captured by the load path itself — no _LastMaterial juggling needed.
        ' Dirty del ARCHIVO de material: ignora el shader type (vive en el NIF, no en el .bgsm) para
        ' no encender los botones Save/SaveAs material por cambiar el tipo de shader a mano.
        Dim equalmaterial As Boolean = Selected_Shape.RelatedMaterial.material Is Nothing OrElse Not Selected_Shape.RelatedMaterial.material.IsMaterialFileDirty()
        ' Diagnóstico (no-op salvo Logger.Enabled): cuando el material aparece modificado, nombrar QUÉ
        ' propiedad difiere del snapshot de carga. Una carga pasiva NO puede ensuciarlo (probado:
        ' GetDifferences(mat, mat.Clone()) siempre vacío) → un dirty implica una mutación post-carga.
        ' Este log captura el culpable real en vez de inferirlo.
        Dim _dirtyMat = Selected_Shape.RelatedMaterial?.material
        If _dirtyMat IsNot Nothing Then
            Logger.LogLazy(Function()
                               Dim diffs = _dirtyMat.GetDirtyDifferences()
                               If diffs.Count = 0 Then Return Nothing
                               Dim parts = diffs.Select(Function(d) $"{d.PropertyName}({If(d.ValueA, "null")}->{If(d.ValueB, "null")})")
                               Return $"[MAT-DIRTY] shape={Selected_Shape.Nombre} fileDirty={Not equalmaterial} diffs: " & String.Join(", ", parts)
                           End Function)
        End If
        ButtonMatCancel.Enabled = Not equalmaterial
        ButtonMatSaveAs.Enabled = Not equalmaterial
        ButtonMatSave.Enabled = Not equalmaterial
        ButtonMatLoad.Enabled = True
        ButtonSave.Enabled = Not ButtonMatSave.Enabled And _Editando
        ButtonCancel.Enabled = Not ButtonMatSave.Enabled And _Editando
        ComboBoxShapes.Enabled = equalmaterial
        ' ⛔ HELPER SHAPES: sin BSShaderProperty no hay material que editar, y el camino automatico
        ' fabricaba uno (ver el gate de Lee_Comboselected_Material). Deshabilitar el GRUPO apaga tambien
        ' los cuatro botones de material, que viven en TableLayoutPanel3 adentro de el; ComboBoxShapes
        ' esta en GroupBox6, asi que la navegacion entre shapes NO se congela.
        ' Se pregunta por el SHADER (mitad estructural), no por IsHelperShape: una shape con bit0 y
        ' material valido es perfectamente editable.
        GroupBox1.Enabled = Selected_Shape Is Nothing OrElse Selected_Shape.RelatedNifShader IsNot Nothing
        ActualizarBotonesHelper()
    End Sub

    ''' <summary>Thin caller: el alta del shader vacio vive en la LIBRERIA
    ''' (<see cref="Nifcontent_Class_Manolo.CrearShaderVacio"/>), con el mismo helper de alta que la conversion de
    ''' familia. ⛔ UNICO camino por el que una shape helper recibe un shader, y solo desde el boton "Make shape
    ''' renderable" (antes corria solo al abrir el editor y le metia shader a los proxies de HDT-SMP). Name VACIO =
    ''' material embebido: GetRelatedMaterial lo lee sin guard en el epilogo.</summary>
    Private Sub CrearShaderVacio(shape As Shape_class)
        shape.ParentSliderSet.NIFContent.CrearShaderVacio(shape.RelatedNifShape)
    End Sub

    ''' <summary>Epilogo COMUN de Convert / Make helper.
    ''' <para>⛔ REGLA: adentro del If va SOLO lo que depende de que haya cambiado el BINDING DEL SHADER;
    ''' todo lo que depende de que EL NIF SE MUTO va afuera, incondicional. Las dos de afuera son
    ''' load-bearing: <c>Iniciado_Edit</c> es el UNICO que habilita el Save del proyecto (sin el, el
    ''' usuario ve el cambio en el viewport y al cerrar se descarta el clon EN SILENCIO), y
    ''' <c>RequestPreviewRebucketAndRedraw</c> repinta —la rama que solo apaga el bit0 es justamente la
    ''' unica cuyo efecto es visual— y ademas re-bucketea: el bucket sale de
    ''' HasAlphaBlend/HasAlphaTest/Decal, o sea del MATERIAL, y el detector de staleness no puede verlo
    ''' porque la cantidad de meshes no cambia. Y el orden OPAQUE/CUTOUT decide empates de profundidad
    ''' con DepthFunc=Lequal, que es EL MISMO mecanismo del bug que este trabajo vino a arreglar.</para>
    ''' <para>El refresco se decide MIDIENDO si el shader resuelto cambio, no por boton: <c>GetShader</c>
    ''' tiene un fallback por la lista <c>Properties</c>, asi que existe un estado donde Make helper no
    ''' cambia el binding y refrescar seria destructivo (reemplaza el objeto material al que esta
    ''' bindeado el PropertyGrid).</para></summary>
    Private Sub EpilogoHelper(shaderAntes As INiShader)
        If Not Object.ReferenceEquals(shaderAntes, Selected_Shape.RelatedNifShader) Then
            Selected_Shape.ParentSliderSet.NIFContent.ReleerMaterial(Selected_Shape.RelatedNifShape)
            If Not WM_RenderExtensions.GateMutantOn("ed10-block-not-noted") Then AnotarBloques()
            Lee_Materials()
        End If
        Iniciado_Edit()
        RequestPreviewRebucketAndRedraw()
        ActualizarBotonesHelper()
    End Sub

    Private Sub btnConvertToRenderable_Click(sender As Object, e As EventArgs) Handles btnConvertToRenderable.Click
        If Selected_Shape Is Nothing Then Exit Sub
        Dim sinShader As Boolean = IsNothing(Selected_Shape.RelatedNifShader)
        ' Dos avisos, uno por rama: en la rama del bit0 NO se le da ningun material, asi que el texto de
        ' la otra afirmaria algo que no ocurre.
        Dim msg As String
        ' Aviso de geometria ANTES de mutar, de la MISMA consulta que usa la ley unica (CompletarCanalesParaLighting).
        Dim avisoCanales = If(sinShader, Nifcontent_Class_Manolo.AvisoCanalesParaLighting(Selected_Shape.IR_Geometry), Nothing)
        If sinShader Then
            msg = "This shape has no shader property: it is auxiliary geometry (collision, marker) that the engine never draws." & vbCrLf & vbCrLf &
                  "An empty material will be created and the shape will become VISIBLE in-game." & vbCrLf & vbCrLf &
                  If(avisoCanales Is Nothing, "", avisoCanales & vbCrLf & vbCrLf) & "Continue?"
        Else
            msg = "This shape already has a material, but it is flagged as hidden (NiAVObject flags bit 0)." & vbCrLf & vbCrLf &
                  "That flag will be cleared and the shape will become VISIBLE in-game. The material is not touched." & vbCrLf & vbCrLf & "Continue?"
        End If
        ' ⛔ El aviso va ANTES de tocar nada: un MsgBox en el medio de la secuencia bombea mensajes y
        ' dejaria ver el NIF a mitad de camino.
        If MsgBox(msg, vbYesNo + vbQuestion, "Make shape renderable") <> vbYes Then Exit Sub

        Dim shaderAntes = Selected_Shape.RelatedNifShader
        Dim geomAntes = Selected_Shape.IR_Geometry
        Dim normalesAntes = geomAntes.HasNormals, tangentesAntes = geomAntes.HasTangents
        Try
            If sinShader Then
                CrearShaderVacio(Selected_Shape)
                ' La geometria que un Lighting necesita: MISMA ley que la conversion (decision del usuario).
                Selected_Shape.ParentSliderSet.NIFContent.CompletarCanalesParaLighting(Selected_Shape)
            End If
            ' SIEMPRE: es la otra mitad del predicado. Una shape con bit0 y shader ya es renderizable
            ' salvo por el bit.
            Selected_Shape.ParentSliderSet.NIFContent.ClearShapeHidden(Selected_Shape.RelatedNifShape)
        Catch ex As Exception
            MsgBox("Could not convert the shape: " & ex.Message, vbOKOnly + vbCritical, "Make shape renderable")
            Exit Sub
        End Try
        EpilogoHelper(shaderAntes)
        If normalesAntes <> geomAntes.HasNormals OrElse tangentesAntes <> geomAntes.HasTangents Then Process_render_Changes(True)
    End Sub

    Private Sub btnMakeHelper_Click(sender As Object, e As EventArgs) Handles btnMakeHelper.Click
        If Selected_Shape Is Nothing Then Exit Sub
        If MsgBox("The engine will stop drawing this shape: its shader property (and its texture set and" & vbCrLf &
                  "controllers, if they end up unused) will be removed, and NiAVObject flags bit 0 will be set." & vbCrLf & vbCrLf &
                  "The assigned material is lost." & vbCrLf & vbCrLf & "Continue?",
                  vbYesNo + vbExclamation, "Make shape hidden") <> vbYes Then Exit Sub

        Dim shaderAntes = Selected_Shape.RelatedNifShader
        Try
            QuitarShaderYClausura(Selected_Shape)
            Selected_Shape.ParentSliderSet.NIFContent.SetShapeHidden(Selected_Shape.RelatedNifShape)
        Catch ex As Exception
            MsgBox("Could not convert the shape: " & ex.Message, vbOKOnly + vbCritical, "Make shape hidden")
            Exit Sub
        End Try
        EpilogoHelper(shaderAntes)
    End Sub

    ''' <summary>Thin caller: la cirugia sobre el grafo de bloques vive en la LIBRERIA
    ''' (<see cref="Nifcontent_Class_Manolo.RemoveShaderAndOrphanClosure"/>), no en un Form. Asi el
    ''' probe de byte-diff ejercita el CODIGO REAL en vez de una copia.</summary>
    Private Sub QuitarShaderYClausura(shape As Shape_class)
        shape.ParentSliderSet.NIFContent.RemoveShaderAndOrphanClosure(shape.RelatedNifShape)
    End Sub

    ''' <summary>Enablement de los botones ESTRUCTURALES de la pestana Tools (Make renderable / Make hidden /
    ''' Convert shader / Clone / Split). Se llama desde Iniciado_Edit (cambio de shape, edicion de material) y en el
    ''' epilogo de cada boton.
    ''' <para>⛔ El predicado de familia es UNO y vive en la libreria:
    ''' <see cref="Nifcontent_Class_Manolo.AdmiteReapuntarPorRef"/> (BSTriShape o NiGeometry, sin shader ni alpha en
    ''' la lista Properties). Lo que hacia `esBs` —cortar el nulo y la familia— lo hace ahi para las dos familias; los
    ''' *_col.nif y EditorMarker de SSE (NiTriShape) quedan habilitados por decision del usuario.</para>
    ''' <para>⛔ `MaterialLimpio` los mete a TODOS bajo el MISMO candado que ya protege a ComboBoxShapes de perder
    ''' ediciones de material sin guardar (Split incluido, decision del usuario).</para>
    ''' <para>Convert shader: el motivo de negacion sale de
    ''' <see cref="Nifcontent_Class_Manolo.MotivoParaNoConvertirShader"/> (la MISMA guarda que corre la conversion) y
    ''' se muestra en el tooltip y en la etiqueta debajo — un boton deshabilitado no dispara su tooltip en
    ''' WinForms.</para></summary>
    Private Sub ActualizarBotonesHelper()
        Dim s = Selected_Shape
        Dim nif = s?.ParentSliderSet?.NIFContent
        Dim limpio = MaterialLimpio
        Dim reapuntable As Boolean = s IsNot Nothing AndAlso nif IsNot Nothing AndAlso nif.AdmiteReapuntarPorRef(s.RelatedNifShape)
        btnConvertToRenderable.Enabled = reapuntable AndAlso s.IR_IsHiddenInFile AndAlso limpio
        btnMakeHelper.Enabled = reapuntable AndAlso Not s.IR_IsHiddenInFile AndAlso limpio

        Dim motivo As String
        If s Is Nothing OrElse nif Is Nothing Then
            motivo = "No shape selected."
        Else
            motivo = nif.MotivoParaNoConvertirShader(s.RelatedNifShape, s.RelatedMaterial?.material)
            If motivo Is Nothing AndAlso Not limpio Then motivo = "Save or cancel the pending material changes first."
        End If
        btnConvertShader.Text = TextoBotonConvertirShader(nif, s?.RelatedNifShader)
        btnConvertShader.Enabled = motivo Is Nothing
        ToolTip1.SetToolTip(btnConvertShader, If(motivo, "Replace the shape's shader with one of the other family (Lighting <-> Effect), keeping every value both families share."))
        LabelConvertShaderMotivo.Text = If(motivo, "")

        ButtonCloneShape.Enabled = ShapeCloneHelper.CanClone(s) AndAlso limpio
        ButtonSplitShape.Enabled = s IsNot Nothing AndAlso limpio
    End Sub

    ''' <summary>Texto del boton segun el shader actual y el VOCABULARIO DEL NIF (BGSM/BGEM sólo existen en FO4; en
    ''' Skyrim el material vive en el shader).</summary>
    Private Shared Function TextoBotonConvertirShader(nif As Nifcontent_Class_Manolo, shad As INiShader) As String
        Dim fo4 = nif IsNot Nothing AndAlso nif.Vocabulario() = Nifcontent_Class_Manolo.VocabularioDeShader.Fo4
        If TypeOf shad Is BSLightingShaderProperty Then Return If(fo4, "Convert to Effect shader (BGEM)", "Convert to Effect shader")
        If TypeOf shad Is BSEffectShaderProperty Then Return If(fo4, "Convert to Lighting shader (BGSM)", "Convert to Lighting shader")
        Return "Convert shader family"
    End Function

    Private Sub btnConvertShader_Click(sender As Object, e As EventArgs) Handles btnConvertShader.Click
        Dim s = Selected_Shape
        If s Is Nothing Then Exit Sub
        Dim nif = s.ParentSliderSet.NIFContent
        Dim mat = s.RelatedMaterial?.material
        Dim motivo = nif.MotivoParaNoConvertirShader(s.RelatedNifShape, mat)
        If motivo IsNot Nothing Then
            MsgBox(motivo, vbOKOnly + vbExclamation, "Convert shader")
            Exit Sub
        End If

        ' Lista MEDIDA de lo que se pierde para ESTA shape: la conversion REAL sobre una copia del NIF. Si la
        ' simulacion falla, la real fallaria igual sobre los mismos datos: se niega ANTES de tocar el NIF vivo.
        Dim perdidas As List(Of String)
        Try
            perdidas = nif.PerdidasAlConvertirShader(s.RelatedNifShape, mat)
        Catch ex As Exception
            Logger.LogLazy(Function() $"[CONVERT-SHADER] simulation failed for '{s.Nombre}': {ex}")
            MsgBox("The shader cannot be converted: " & ex.Message, vbOKOnly + vbExclamation, "Convert shader")
            Exit Sub
        End Try
        If perdidas Is Nothing Then
            ' Nothing = la simulacion no pudo correr (shape/material no encontrados en la copia): no se promete nada.
            MsgBox("The shader cannot be converted: the conversion could not be simulated on a copy of the mesh.", vbOKOnly + vbExclamation, "Convert shader")
            Exit Sub
        End If

        Dim shad = s.RelatedNifShader
        Dim aEfecto = TypeOf shad Is BSLightingShaderProperty
        Dim fo4 = nif.Vocabulario() = Nifcontent_Class_Manolo.VocabularioDeShader.Fo4
        Dim msg As New Text.StringBuilder()
        msg.AppendLine(If(aEfecto, "The shape's Lighting shader will be replaced by an Effect shader.",
                                   "The shape's Effect shader will be replaced by a Lighting shader."))
        msg.AppendLine()
        Dim nombreMaterial = TryCast(shad, BSShaderProperty)?.Name?.String
        If fo4 AndAlso Not String.IsNullOrEmpty(nombreMaterial) Then
            msg.AppendLine($"The link to '{nombreMaterial}' is replaced by an EMBEDDED material holding the current values. The file on disk is not touched.")
            msg.AppendLine()
        End If
        If perdidas.Count = 0 Then
            msg.AppendLine("Every current value is kept.")
        Else
            msg.AppendLine("Values that change or are lost with the other shader family:")
            For Each p In perdidas.Take(25)
                msg.AppendLine("  - " & p)
            Next
            If perdidas.Count > 25 Then msg.AppendLine($"  ... and {perdidas.Count - 25} more")
        End If
        ' Controllers que se BORRAN (shader viejo y alpha si el plan lo quita), con la MISMA decision de clausura que
        ' el borrado real: si una hermana comparte el bloque, sus controllers quedan y no se cuentan. Los animados por
        ' una secuencia ya negaron la conversion arriba.
        Dim sueltos = nif.ControllersQueSeBorranAlConvertir(s.RelatedNifShape, mat)
        If sueltos > 0 Then
            msg.AppendLine()
            msg.AppendLine($"{sueltos} controller(s) of the removed shader/alpha blocks (not driven by any animation sequence) will be removed with them.")
        End If
        Dim geom = s.IR_Geometry
        Dim avisoCanales = If(aEfecto, Nothing, Nifcontent_Class_Manolo.AvisoCanalesParaLighting(geom))
        If avisoCanales IsNot Nothing Then
            msg.AppendLine()
            msg.AppendLine(avisoCanales)
        End If
        msg.AppendLine()
        msg.Append("Continue?")
        ' ⛔ El aviso va ANTES de tocar nada: un MsgBox en el medio bombea mensajes y dejaria ver el NIF a medias.
        If MsgBox(msg.ToString(), vbYesNo + vbQuestion, "Convert shader") <> vbYes Then Exit Sub

        Dim shaderAntes = s.RelatedNifShader
        Dim normalesAntes = geom.HasNormals
        Dim tangentesAntes = geom.HasTangents
        Try
            nif.ConvertirFamiliaDeShader(s, mat)
        Catch ex As Exception
            ' La simulacion paso, asi que esto no deberia ocurrir; si ocurre, el NIF puede haber quedado a medias:
            ' se resincroniza el editor con lo que haya y se le dice al usuario que descarte la edicion.
            EpilogoHelper(shaderAntes)
            Process_render_Changes(True)
            MsgBox("Could not convert the shader: " & ex.Message & vbCrLf & vbCrLf &
                   "The shape may be left half converted. Use Cancel to discard this edit session (nothing has been saved).",
                   vbOKOnly + vbCritical, "Convert shader")
            Exit Sub
        End Try
        EpilogoHelper(shaderAntes)
        ' Normales/tangentes nuevas en el NIF: el preview tiene que releer la geometria (VBOs), no solo repintar.
        If normalesAntes <> geom.HasNormals OrElse tangentesAntes <> geom.HasTangents Then Process_render_Changes(True)
    End Sub

    Private Sub ButtonCloneShape_Click(sender As Object, e As EventArgs) Handles ButtonCloneShape.Click
        Dim s = Selected_Shape
        If Not ShapeCloneHelper.CanClone(s) OrElse Selected_Slider Is Nothing Then Exit Sub
        ' Como OS (OnDupeShape): el nombre lo elige el usuario y tiene que ser unico.
        Dim propuesto = Selected_Slider.Check_Unique_Shapename(s.Target & "_Clone")
        Dim nombre = InputBox("Name of the new shape:", "Clone shape", propuesto)
        If String.IsNullOrWhiteSpace(nombre) Then Exit Sub
        nombre = nombre.Trim()
        ' Validacion unica de nombres de shape (proyecto + NIF, Latin-1, separadores, limites de .tri/.osd).
        Dim motivoNombre = ShapeRenameHelper.MotivoNombreInvalido(Selected_Slider, nombre, formaDeDatos:=s)
        If motivoNombre IsNot Nothing Then
            MsgBox(motivoNombre, vbOKOnly + vbExclamation, "Clone shape")
            Exit Sub
        End If
        If MsgBox($"Clone '{s.Target}' as '{nombre}'?" & vbCrLf & vbCrLf &
                  "The copy gets its own material, the shape's morphs for every slider and the animation entries of this NIF's sequences that drive the shape's own controllers." & vbCrLf &
                  "It does NOT get physics (physics is assigned by shape name)." & vbCrLf & vbCrLf &
                  "Changes stay in memory until you save.",
                  vbYesNo + vbQuestion, "Clone shape") <> vbYes Then Exit Sub
        Dim ajenos = 0
        Try
            ajenos = ShapeCloneHelper.Clone(s, Selected_Slider, nombre).AnimacionAjena
            Selected_Slider.InvalidateShapeDataLookupCache()
            Selected_Slider.RebuildShapeDataLookupCache()
            ComboBoxShapes.Items.Insert(ComboBoxShapes.SelectedIndex + 1, nombre)
            ButtonRemoveSHape.Enabled = ComboBoxShapes.Items.Count > 1
            ButtonRenameShape.Enabled = ComboBoxShapes.Items.Count > 0
            Iniciado_Edit()
            Process_render_Changes(True)
        Catch ex As Exception
            MsgBox("Clone failed: " & ex.Message, vbCritical, "Clone shape")
            Exit Sub
        End Try
        If ajenos > 0 Then MsgBox(TextoAnimacionAjena(ajenos), vbOKOnly + vbInformation, "Clone shape")
    End Sub

    Private Sub ButtonRenameShape_Click(sender As Object, e As EventArgs) Handles ButtonRenameShape.Click
        Dim s = Selected_Shape
        If s Is Nothing OrElse Selected_Slider Is Nothing Then Exit Sub
        Dim nombre = InputBox("New name for the shape:", "Rename shape", s.Nombre)
        If String.IsNullOrWhiteSpace(nombre) Then Exit Sub
        nombre = nombre.Trim()
        If String.Equals(nombre, s.Nombre, StringComparison.Ordinal) Then Exit Sub
        ' El MISMO plan que el rename (validacion, nombres de datos, morphs externos legibles, XML de fisica).
        Dim motivo = ShapeRenameHelper.MotivoParaNoRenombrar(s, Selected_Slider, nombre)
        If motivo IsNot Nothing Then
            MsgBox(motivo, vbOKOnly + vbExclamation, "Rename shape")
            Exit Sub
        End If
        If MsgBox($"Rename '{s.Nombre}' to '{nombre}'?" & vbCrLf & vbCrLf &
                  "The mesh, every slider's morph data, the material, this NIF's animation entries and the physics XML are updated." & vbCrLf & vbCrLf &
                  "Changes stay in memory until you save.",
                  vbYesNo + vbQuestion, "Rename shape") <> vbYes Then Exit Sub
        Dim idx = ComboBoxShapes.SelectedIndex
        Try
            ' Todo lo que puede fallar se decide antes de tocar nada (plan): si tira, el proyecto quedo como estaba.
            ShapeRenameHelper.Renombrar(s, Selected_Slider, nombre)
        Catch ex As Exception
            MsgBox("Rename failed: " & ex.Message, vbOKOnly + vbExclamation, "Rename shape")
            Exit Sub
        End Try
        ' Solo el texto: el handler de cambio de shape recargaria el material desde disco (ediciones sin guardar perdidas).
        ComboBoxItemHelper.ReemplazarSinEvento(ComboBoxShapes, idx, nombre, AddressOf ComboBoxShapes_SelectedIndexChanged)
        Iniciado_Edit()
    End Sub

    Private Sub Finalizado_Edit()
        _Editando = False
        RaiseEvent Edit_Ended()
        ButtonCancel.Enabled = False
        ButtonSave.Enabled = False
    End Sub
    Public ReadOnly Property GrayscaleBMP_Rotated As Bitmap
        Get
            Dim fil As String = FO4UnifiedMaterial_Class.CorrectTexturePath(Selected_Material.GreyscaleTexture)

            If String.Equals(fil, Last_BMP_Name, StringComparison.OrdinalIgnoreCase) = False Then
                DisposeLastBitmap()

                Last_BMP = CreateBitmapFromDDS(FilesDictionary_class.GetBytes(fil))
                If Not IsNothing(Last_BMP) Then
                    Last_BMP.RotateFlip(RotateFlipType.Rotate270FlipNone)
                End If

                Last_BMP_Name = fil
            End If

            Return Last_BMP
        End Get
    End Property

    Private ReadOnly bones_list As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private _LastBonesSignature As String = ""
    Private _LastSliderLayoutSignature As String = ""
    Private Function BuildBonesSignature() As String
        If IsNothing(Selected_Slider) Then Return ""

        Dim names = Selected_Slider.Shapes.
        SelectMany(Function(shap) shap.RelatedBones.Select(Function(bon) bon.Name.String)).
        Distinct(StringComparer.OrdinalIgnoreCase).
        OrderBy(Function(n) n, StringComparer.OrdinalIgnoreCase)

        Return String.Join("|", names)
    End Function

    Private Function BuildSliderLayoutSignature() As String
        If IsNothing(Selected_Preset) Then Return ""

        Dim layoutItems = Selected_Preset.Sliders.
        Where(Function(pf) pf.Size = Selected_size).
        OrderBy(Function(pf) pf.Category, StringComparer.OrdinalIgnoreCase).
        ThenBy(Function(pf) pf.Name, StringComparer.OrdinalIgnoreCase).
        Select(Function(pf) pf.Category & "|" & pf.Name & "|" & pf.DisplayName & "|" & CInt(pf.Size).ToString)

        Return String.Join("||", layoutItems)
    End Function

    Private _SuppressPresetSliderEvents As Boolean = False

    ''' <summary>
    ''' Reposa los valores en los controles que YA existen — el camino que corre en cada cambio de
    ''' preset, porque la firma de layout sólo mira nombres/categorías/talla y ésas no cambian.
    '''
    ''' ⛔ PERF: esto hacía un <c>Selected_Preset.Sliders.Find(...)</c> lineal POR CONTROL. Son ~350
    ''' controles contra ~1.100 entradas (el catálogo de SSE trae 311 sliders × 3 tallas más los del
    ''' proyecto) ⇒ ~385.000 comparaciones case-insensitive por cada cambio de preset. Se indexa una
    ''' vez y queda O(n+m).
    ''' El <c>SuspendLayout</c> es por lo mismo: cada <c>tb.Value = …</c> dispara layout del
    ''' TableLayoutPanel, y son 350.
    ''' </summary>
    Private Sub UpdateExistingSliderControls()
        Dim osRange = WM_Config.GetOsSliderRange()
        Dim porNombre As New Dictionary(Of String, PresetSlider_Class)(StringComparer.OrdinalIgnoreCase)
        For Each s In Selected_Preset.Sliders
            If s Is Nothing OrElse s.Name Is Nothing OrElse s.Size <> Selected_size Then Continue For
            porNombre(s.Name) = s
        Next

        _SuppressPresetSliderEvents = True
        TableLayoutPanel4.SuspendLayout()
        Try
            For Each tb As FO4_Base_Library.TinySliderTextBox In TableLayoutPanel4.Controls.OfType(Of FO4_Base_Library.TinySliderTextBox)()
                Dim sliderName As String = TryCast(tb.Tag, String)
                If String.IsNullOrWhiteSpace(sliderName) Then Continue For

                Dim presetItem As PresetSlider_Class = Nothing
                If Not porNombre.TryGetValue(sliderName, presetItem) Then Continue For

                Dim newValue As Double = CDbl(presetItem.Value)
                tb.Value = newValue

                If newValue < osRange.Min OrElse newValue > osRange.Max Then
                    tb.BackColor = Color.LightYellow
                Else
                    tb.BackColor = SystemColors.Control
                End If
            Next
        Finally
            TableLayoutPanel4.ResumeLayout()
            _SuppressPresetSliderEvents = False
        End Try
    End Sub

    Private Sub DynamicPresetTrackBar_Scroll(sender As Object, e As EventArgs)
        If _SuppressPresetSliderEvents Then Exit Sub
        Dim tb = DirectCast(sender, FO4_Base_Library.TinySliderTextBox)
        Dim sliderName As String = TryCast(tb.Tag, String)
        If String.IsNullOrWhiteSpace(sliderName) Then Exit Sub

        Dim presetItem As PresetSlider_Class =
        Selected_Preset.Sliders.Find(Function(s) s.Name.Equals(sliderName, StringComparison.OrdinalIgnoreCase) AndAlso s.Size = Selected_size)

        If IsNothing(presetItem) Then Exit Sub

        presetItem.Value = CSng(tb.Value)
        PropagateSliderEdit(sliderName)
        pendingValuePreset = True
        If Not PresetscrollTimer.Enabled Then PresetscrollTimer.Start()
    End Sub

    ''' <summary>
    ''' Propaga la edicion de un slider a las entradas de OTROS pesos del preset del editor.
    '''
    ''' Hace falta porque el trackbar escribe SOLO la entrada del peso visible, y quien decide que
    ''' entrada lee el build es otra ley: <c>ResolvePresetValue</c> en FO4 prefiere <c>Default</c> y
    ''' si no <c>Big</c>; en SSE reparte por peso (<c>Small</c> para el pase Small, cualquier otra para
    ''' el resto). Sin propagar, una edicion hecha en la vista equivocada no llegaba al .nif.
    '''
    ''' ⛔ Y hace falta acotarla, porque el preset se COMPARTE entre sliderSets y juegos, y
    ''' <c>SavePresetXml</c> serializa las tres entradas. Aplastar <c>Small</c> con el valor de
    ''' <c>Big</c> "porque en este set los pesos son el mismo numero" le rompe el <c>_0</c> a todos los
    ''' otros sliderSets que usen ese preset. De ahi las tres reglas:
    ''' <list type="bullet">
    ''' <item><b>Un ZAP va a los tres pesos.</b> No es por peso: el handler del checkbox de BodySlide
    ''' escribe los dos, y el build decide los zaps SIEMPRE con el valor BIG (BodySlideApp.cpp).</item>
    ''' <item><b>Set sin salida por peso</b> (<c>Multisize()</c> False — SIEMPRE en FO4, que esta
    ''' hard-gateado, y en SSE sin <c>GenWeights</c>): el peso no existe para este set, el build
    ''' resuelve por <c>Default</c>/<c>Big</c>. Se escriben esos dos.</item>
    ''' <item><b>Set multisize:</b> <c>Default</c> y <c>Big</c> son EL MISMO peso para el resolver
    ''' (<c>size &lt;&gt; Small</c>) ⇒ se mantienen en sincronia entre si; <c>Small</c> es independiente
    ''' y NUNCA se toca desde una edicion de los otros dos, ni al reves.</item>
    ''' </list>
    '''
    ''' ⛔ ACA NO SE REIMPLEMENTA EL PRE-PASE DE zapToggles. Ese vive en
    ''' <see cref="SliderSet_Class.ApplyZapToggles"/>, es la replica fiel de la fase 0
    ''' (BodySlideApp.cpp) y corre en el MISMO <c>SetPreset</c> que alimenta al preview y al
    ''' build ⇒ el editor y el .nif no pueden divergir. Que el preset del editor tenga una entrada para
    ''' cada slider hace que el default volteado no aflore: eso es CANONICO —
    ''' <c>GetBigPresetValue(preset, name, def/100)</c> (BodySlideApp.cpp) usa el default solo como
    ''' fallback, y el comentario del propio canonico lo dice: "Toggled zap default values are read in
    ''' later code <b>if no preset overwrites it</b>". Con un preset escaso (uno de disco) el toggle si
    ''' actua, por los dos caminos igual.
    '''
    ''' ⛔ Un intento anterior calculaba aca el resultado de la fase 0 y lo escribia en el preset.
    ''' Rompia tres cosas: pisaba el valor del zap recien movido cuando ese zap era destino de otro
    ''' (con la cadena real de CBBE "Remove Top" → "TopZap" → "Backpack Support", <c>TopZap</c> quedaba
    ''' inmovible); comparaba contra el default CRUDO mientras escribia el VOLTEADO, con lo que cada
    ''' evento de Scroll realimentaba al siguiente durante un arrastre; y creaba entradas de preset
    ''' sobre la marcha.
    ''' </summary>
    Private Sub PropagateSliderEdit(sliderName As String)
        If Selected_Slider Is Nothing OrElse Selected_Preset Is Nothing Then Exit Sub

        ' OrdinalIgnoreCase: el Tag del trackbar sale del CATALOGO, y el catalogo se casa con los
        ' sliders del set por un dict OrdinalIgnoreCase. Con Ordinal, un .osp que escriba `belly`
        ' contra un catalogo que diga `Belly` no encontraba el slider y no se propagaba nada — en FO4
        ' con la vista en Big o Small eso dejaba la edicion sin llegar ni al preview ni al .nif.
        ' (El Ordinal de ApplyZapToggles es otra cosa: ahi replica el operator[] del canonico.)
        Dim movido = Selected_Slider.SliderConNombre(sliderName)
        If movido Is Nothing Then Exit Sub

        ' `bZap && !bUV` — la guarda de la FASE 1 (BodySlideApp.cpp), que es la que decide con
        ' que peso se lee el slider. ⛔ NO lleva `Not IsClamp`: ese `continue` es de la fase 0
        ' (:4288), que sirve para otra cosa (a quien se le mira el zapToggles). Un slider
        ' zap+clamp SI lo zapea el build, y WM tambien (ResolveSlider y Zap_Setting_Big usan
        ' `IsZap AndAlso Not IsUV`), asi que tiene que entrar al propagado.
        Dim esZap As Boolean = movido.IsZap AndAlso Not movido.IsUV

        Dim destinos As New HashSet(Of WM_Config.SliderSize)()
        If esZap Then
            destinos.Add(WM_Config.SliderSize.Default)
            destinos.Add(WM_Config.SliderSize.Big)
            destinos.Add(WM_Config.SliderSize.Small)
        ElseIf Not Selected_Slider.Multisize() Then
            destinos.Add(WM_Config.SliderSize.Default)
            destinos.Add(WM_Config.SliderSize.Big)
        ElseIf Selected_size <> WM_Config.SliderSize.Small Then
            destinos.Add(WM_Config.SliderSize.Default)
            destinos.Add(WM_Config.SliderSize.Big)
        End If
        destinos.Remove(Selected_size)
        If destinos.Count = 0 Then Exit Sub

        Dim valor As Single = Single.NaN
        For Each pf In Selected_Preset.Sliders
            If pf.Size = Selected_size AndAlso String.Equals(pf.Name, movido.Nombre, StringComparison.OrdinalIgnoreCase) Then
                valor = pf.Value
                Exit For
            End If
        Next
        If Single.IsNaN(valor) Then Exit Sub

        Dim toco As Boolean = False
        For Each pf In Selected_Preset.Sliders
            If Not destinos.Contains(pf.Size) Then Continue For
            If Not String.Equals(pf.Name, movido.Nombre, StringComparison.OrdinalIgnoreCase) Then Continue For
            If pf.Value <> valor Then
                pf.Value = valor
                toco = True
            End If
        Next

        ' Refleja en los trackbars lo que se movio por debajo (con los eventos suprimidos). Solo si
        ' hubo cambio: esto corre por evento de Scroll, o sea por WM_MOUSEMOVE del arrastre.
        If toco Then UpdateExistingSliderControls()
    End Sub

    Private Sub DynamicPresetTrackBar_MouseUp(sender As Object, e As EventArgs)
        If pendingValuePreset Then
            Habilita_Preset_Botones(True)
            Process_render_Changes(False)
            pendingValuePreset = False
        End If

        PresetscrollTimer.Stop()
    End Sub
    Private Sub Lee_Bones()
        Dim newSignature As String = BuildBonesSignature()

        If newSignature = _LastBonesSignature AndAlso ListView1.Items.Count > 0 Then
            Lee_Zaps()
            If Not IsNothing(Selected_Shape) Then MarcaBones()
            Exit Sub
        End If

        bones_list.Clear()

        ListView1.BeginUpdate()
        ListView1.Items.Clear()

        For Each shap In Selected_Slider.Shapes
            For Each bon In shap.RelatedBones
                bones_list.Add(bon.Name.String)
            Next
        Next

        TreeViewSkeleton.SuspendLayout()
        TreeViewSkeleton.BeginUpdate()
        TreeViewSkeleton.Nodes.Clear()

        If SkeletonInstance.Default.HasSkeleton Then
            For Each it In SkeletonInstance.Default.SkeletonStructure
                Recurse(Nothing, it)
            Next
        End If

        TreeViewSkeleton.Sort()
        TreeViewSkeleton.ExpandAll()
        TreeViewSkeleton.EndUpdate()
        TreeViewSkeleton.ResumeLayout()

        ListView1.Items.AddRange(
        bones_list.
            OrderBy(Function(pf) pf, StringComparer.OrdinalIgnoreCase).
            Select(Function(pf) New ListViewItem({pf, "0"}) With {.Name = pf}).
            ToArray())

        ListView1.EndUpdate()

        _LastBonesSignature = newSignature

        Lee_Zaps()
        If Not IsNothing(Selected_Shape) Then MarcaBones()
    End Sub
    Private Sub Recurse(Parentnode As TreeNode, sknode As HierarchiBone_class)
        Dim node As TreeNode
        If IsNothing(Parentnode) Then
            node = TreeViewSkeleton.Nodes.Add(sknode.BoneName)
        Else
            node = Parentnode.Nodes.Add(sknode.BoneName)
        End If
        If bones_list.Contains(sknode.BoneName) Then
            node.Tag = True
            node.ForeColor = Color.Blue
        Else
            node.Tag = False
            node.ForeColor = Color.DarkGray
        End If
        For Each ch In sknode.Childrens
            Recurse(node, ch)
        Next
    End Sub

    Private Selected_Preset As New SlidersPreset_Class
    Private Selected_Pose As Poses_class = Nothing
    Private ComboSelected_Pose As Poses_class = Nothing

    Private Selected_Pose_Transform As PoseTransformData = Nothing
    Private nif_cat = "(NIF)"
    Private Slid_cat = "(Preset)"
    Private Sub Actualiza_Preset()
        Selected_Preset.Sliders.Clear()

        ' De las categorias
        For Each Cat In WM_SliderPresets.Categories
            For Each slid In Cat.Value
                For x = 0 To 2
                    Dim sli As New PresetSlider_Class With {.Name = slid(0), .DisplayName = slid(1), .Value = 0, .Category = Cat.Key, .Size = x}
                    Selected_Preset.Sliders.Add(sli)
                Next
            Next
        Next

        ' Lookup O(1): name ? lista de PresetSlider_Class por size
        Dim presetLookup As Dictionary(Of String, List(Of PresetSlider_Class)) =
            Selected_Preset.Sliders.
            GroupBy(Function(s) s.Name, StringComparer.OrdinalIgnoreCase).
            ToDictionary(Function(g) g.Key, Function(g) g.ToList(), StringComparer.OrdinalIgnoreCase)

        If Not IsNothing(Selected_Slider) Then
            ' De las formas
            For Each slid In Selected_Slider.Sliders
                Dim matches As List(Of PresetSlider_Class) = Nothing
                If presetLookup.TryGetValue(slid.Nombre, matches) Then
                    Dim sli0 = matches.FirstOrDefault(Function(s) s.Size = WM_Config.SliderSize.Default)
                    ' Default_Setting(size) y NO los atributos big/small crudos: el despacho es por
                    ' GenWeights (SliderData::LoadSliderData — sin genWeights, defBig = defSmall =
                    ' `default`). Leer los crudos daba 0 en todo .osp sin genWeights, y en SSE la
                    ' rama por size de ResolvePresetValue hace que ese 0 del Big PISE al Default:
                    ' un zap con default 100 quedaba apagado y encima disparaba sus zapToggles solo.
                    If Not IsNothing(sli0) Then sli0.Value = slid.Default_Setting(WM_Config.SliderSize.Default)
                    Dim sliB = matches.FirstOrDefault(Function(s) s.Size = WM_Config.SliderSize.Big)
                    If Not IsNothing(sliB) Then sliB.Value = slid.Default_Setting(WM_Config.SliderSize.Big)
                    Dim sliS = matches.FirstOrDefault(Function(s) s.Size = WM_Config.SliderSize.Small)
                    If Not IsNothing(sliS) Then sliS.Value = slid.Default_Setting(WM_Config.SliderSize.Small)
                Else
                    ' LOS TRES pesos, igual que la rama de arriba (los sliders catalogados). Crear una
                    ' sola entrada, la del size visible, dejaba inertes a los sliders del proyecto —
                    ' los "(NIF)": zaps de outfit, TopZap, Backpack Support... En FO4 el build resuelve
                    ' por Default y si no por Big (OSP_Clases ResolvePresetValue), asi que con la vista
                    ' en Small no encontraba ninguna y caia al default del sliderset; en SSE pasaba lo
                    ' mismo al reves para Zap_Setting_Big, que se resuelve SIEMPRE con Big.
                    ' Ademas deja el preset guardado COMPLETO: con las tres tallas presentes, la
                    ' aplicacion del preset de mas abajo toma cada ranura de su propia entrada.
                    Dim creadas As New List(Of PresetSlider_Class)
                    For x = 0 To 2
                        Dim sz = CType(x, WM_Config.SliderSize)
                        Dim sli As New PresetSlider_Class With {.Name = slid.Nombre, .DisplayName = slid.Nombre,
                                                                .Value = slid.Default_Setting(sz),
                                                                .Category = nif_cat, .Size = sz}
                        Selected_Preset.Sliders.Add(sli)
                        creadas.Add(sli)
                    Next
                    presetLookup(slid.Nombre) = creadas
                End If
            Next
        End If

        ' Del Preset
        If ComboBoxPresets.SelectedIndex <> -1 Then
            Dim Selected_Combo_Preset = WM_SliderPresets.Presets(ComboBoxPresets.Items(ComboBoxPresets.SelectedIndex))
            Selected_Preset.Name = Selected_Combo_Preset.Name
            Selected_Preset.GroupNames = Selected_Combo_Preset.GroupNames.ToList
            Selected_Preset.SetName = Selected_Combo_Preset.SetName
            ' ⭐ LA LEY ES POR SLIDER, NO POR ARCHIVO.
            ' El canonico resuelve cada talla de cada slider por separado: `GetBigPreset`/`GetSmallPreset`
            ' (SliderPresets.cpp) devuelven FALSE cuando ese campo vale el centinela -10000, y
            ' `SliderManager.cpp` hace `ps = defVal` — el default del PROPIO slider. Nunca toma
            ' el valor de otra talla.
            '
            ' ⛔ Antes esto miraba tres flags calculados sobre el PRESET ENTERO
            ' (`nodefault/nobig/nosmall` con `.Sliders.Any(...)`) y, si al archivo le faltaba una clase
            ' de talla completa, `Define_cual_size` la REMAPEABA a otra. Y el disparo es lo normal, no
            ' un borde: `SavePreset` escribe la entrada solo si `SliderHasChanged`, y el writer emite
            ' unicamente `big`/`small` — nunca `both` — asi que TODO preset de BodySlide llega sin
            ' ninguna entrada `default`.
            ' Roto concreto (SSE con GenWeights, preset donde solo se toco el peso alto): la entrada
            ' Small recibia el valor de Big y el `_0.nif` salia con la geometria del peso alto. El caso
            ' espejo era peor: un preset small-only alimentaba `Zap_Setting_Big`, que decide los zaps de
            ' LOS DOS pesos ⇒ cambiaba la topologia de `_0` y `_1`.
            '
            ' ⚠️ `Size = Default` es una invencion de WM (el canonico solo conoce small/big/both). Se
            ' trata como el `both` canonico: alimenta las tres ranuras cuando la especifica falta. Y la
            ' ranura Default —que es la que `ResolvePresetValue` lee PRIMERO en FO4— cae al `big` del
            ' preset, porque en FO4 el canonico resuelve por `GetBigPreset` (BodySlideApp.cpp).
            For Each grupo In Selected_Combo_Preset.Sliders.GroupBy(Function(pf) pf.Name, StringComparer.OrdinalIgnoreCase)
                ' Pliegue EN ORDEN DE DOCUMENTO, que es el modelo del canonico: `SetSliderPreset`
                ' (SliderPresets.cpp) mantiene DOS campos por slider (`b` y `s`) con centinela
                ' -10000, y cada <SetSlider> PISA el que le toca ⇒ gana el ULTIMO del archivo.
                ' ⛔ Agrupar y tomar el primero de cada talla perdia eso, y no solo contra el canonico:
                ' el codigo anterior a este bloque asignaba secuencialmente y tambien era last-wins.
                ' Casos que lo distinguen (presets hechos a mano o mergeados; ni el writer de BodySlide
                ' ni SavePresetXml los producen): dos entradas con el mismo name Y size, y un `both`
                ' DESPUES de un `big` — ahi el canonico deja big = small = valor del both.
                ' `default` es la extension de WM y equivale al `both` canonico: escribe los dos campos.
                Dim valBig As Single = 0 : Dim hayBig As Boolean = False
                Dim valSmall As Single = 0 : Dim haySmall As Boolean = False
                For Each pf In grupo
                    Select Case pf.Size
                        Case WM_Config.SliderSize.Big
                            valBig = pf.Value : hayBig = True
                        Case WM_Config.SliderSize.Small
                            valSmall = pf.Value : haySmall = True
                        Case Else
                            ' Default == `both`: pisa los dos campos.
                            valBig = pf.Value : hayBig = True
                            valSmall = pf.Value : haySmall = True
                    End Select
                Next

                Dim matches As List(Of PresetSlider_Class) = Nothing
                If presetLookup.TryGetValue(grupo.Key, matches) Then
                    ' La ranura Default de WM se alimenta del campo BIG: en FO4 el canonico resuelve por
                    ' `GetBigPresetValue` (BodySlideApp.cpp) y `ResolvePresetValue` lee esa ranura
                    ' primero. Si el campo no quedo escrito, la ranura conserva el default ya sembrado
                    ' del sliderset — que es lo que hace `GetBigPreset` devolviendo false y
                    ' `SliderManager.cpp` cayendo a `defVal`.
                    If hayBig Then
                        Dim sli0 = matches.FirstOrDefault(Function(x) x.Size = WM_Config.SliderSize.Default)
                        If Not IsNothing(sli0) Then sli0.Value = valBig
                        Dim sliB = matches.FirstOrDefault(Function(x) x.Size = WM_Config.SliderSize.Big)
                        If Not IsNothing(sliB) Then sliB.Value = valBig
                    End If
                    If haySmall Then
                        Dim sliS = matches.FirstOrDefault(Function(x) x.Size = WM_Config.SliderSize.Small)
                        If Not IsNothing(sliS) Then sliS.Value = valSmall
                    End If
                Else
                    ' Ni en el catalogo ni en el sliderset: se conservan sus tallas crudas para que el
                    ' round-trip del preset no las pierda, pero con el MISMO last-wins que la rama de
                    ' arriba: `SetSliderPreset` pisa el campo, asi que dos <SetSlider> con el mismo
                    ' name+size dejan UNA entrada con el valor del ultimo.
                    ' ⛔ Sin el dedupe se creaban DOS ranuras del mismo nombre y talla: dos trackbars
                    ' iguales en la lista, el segundo inerte (el Find de SetSliderValue encuentra solo
                    ' el primero), y las dos serializadas por SavePresetXml.
                    Dim creadas As New List(Of PresetSlider_Class)
                    For Each pf In grupo.GroupBy(Function(q) q.Size).Select(Function(g) g.Last())
                        Dim sli As New PresetSlider_Class With {.Name = pf.Name, .DisplayName = pf.Name,
                                                                .Value = pf.Value, .Category = Slid_cat, .Size = pf.Size}
                        Selected_Preset.Sliders.Add(sli)
                        creadas.Add(sli)
                    Next
                    presetLookup(grupo.Key) = creadas
                End If
            Next
        Else
            ' Ola 7g (p7e-10): ningun preset elegido (lista vacia, o el ultimo se borro): nombre, set y grupos por defecto - los
            ' de un preset anterior no tienen que viajar a un "Save As".
#If DEBUG Then
            Dim gateAntes = (Selected_Preset.Name, Selected_Preset.SetName, Selected_Preset.GroupNames)
#End If
            Selected_Preset.Name = ""
            Selected_Preset.SetName = ""
            Selected_Preset.GroupNames = New List(Of String)
#If DEBUG Then
            ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 20): HEAD's work preset - the last preset's name, set and groups kept.
            If WM_RenderExtensions.GateMutantOn("g7-workpreset-keeps") Then
                Selected_Preset.Name = gateAntes.Item1
                Selected_Preset.SetName = gateAntes.Item2
                Selected_Preset.GroupNames = gateAntes.Item3
            End If
#End If
        End If


        Habilita_Preset_Botones(False)
        Pone_SLiders()
    End Sub

    ''' <summary>Habilita los botones de preset. <paramref name="Opcion"/> es "hay una edición en curso".
    ''' <para>⛔ SON DOS EJES INDEPENDIENTES y antes salían del MISMO booleano, uno de ellos negado:
    ''' Guardar/Guardar como/Cancelar dependen de si hay algo sin guardar, pero <b>Borrar depende de si
    ''' hay un preset ELEGIDO</b>. Con `ButtondelPreset.Enabled = Not Opcion`, la llamada
    ''' `Habilita_Preset_Botones(False)` del final de `Actualiza_Preset` dejaba Borrar HABILITADO — y si
    ''' el combo estaba vacío, `Button10_Click` reventaba con NullReferenceException y se llevaba la
    ''' aplicación.</para></summary>
    ''' <summary>True si se puede seguir adelante con un gesto que va a RE-SEMBRAR el preset.
    ''' <para>⛔ <see cref="Actualiza_Preset"/> arranca con <c>Selected_Preset.Sliders.Clear()</c> y
    ''' termina apagando la señal de "sin guardar", o sea que DESCARTA cualquier edición pendiente y
    ''' además borra el aviso que la habría salvado al cerrar. Eso es correcto cuando el usuario lo pidió
    ''' —cambiar de preset, Cancelar, la siembra inicial de <c>MarcaBones</c>— pero NO cuando es efecto
    ''' colateral de otro gesto: cambiar la talla, quitar una shape, crear un zap o borrar un zap. Esos
    ''' cuatro preguntan primero.</para>
    ''' <para>La señal de "hay algo pendiente" es <c>_presetConCambios</c>, que sólo se prende cuando el usuario mueve de
    ''' verdad un slider del preset (<c>DynamicPresetTrackBar_MouseUp</c> y <c>PresetscrollTimer_Tick</c>, los dos únicos
    ''' <c>Habilita_Preset_Botones(True)</c>). Era <c>ButtonSavePreset.Enabled</c>, que ya no sirve: sin preset elegido (ola 7g,
    ''' p7e-10) Guardar queda apagado aunque haya cambios.</para></summary>
    Private Function ConfirmarDescarteDePreset() As Boolean
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 17): HEAD's signal - the Save button, which is off without a preset.
        If WM_RenderExtensions.GateMutantOn("g7-discard-by-savebutton") AndAlso Not ButtonSavePreset.Enabled Then Return True
#End If
        If Not _presetConCambios Then Return True
        Return MsgBox("You have unsaved slider values. Discard them?",
                      vbYesNo Or vbExclamation, "Unsaved slider values") = MsgBoxResult.Yes
    End Function

    ''' <summary>Ola 7g (p7e-10): hay una edicion del preset sin guardar (Habilita_Preset_Botones).</summary>
    Private _presetConCambios As Boolean

    Private Sub Habilita_Preset_Botones(Opcion As Boolean)
        _presetConCambios = Opcion
        Dim hayPreset = (ComboBoxPresets.SelectedIndex <> -1)
        ButtondelPreset.Enabled = hayPreset
        ' Guardar escribe el archivo del preset ELEGIDO: sin ninguno (carpeta de presets vacia) queda "Guardar como" (ola 7g).
        ButtonSavePreset.Enabled = Opcion AndAlso hayPreset
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 17): HEAD's Save - on with an edit, a preset chosen or not.
        If WM_RenderExtensions.GateMutantOn("g7-save-without-preset") Then ButtonSavePreset.Enabled = Opcion
#End If
        ButtonSaveAsPreset.Enabled = Opcion
        ButtonCancelPreset.Enabled = Opcion
    End Sub
    Private Sub Pone_SLiders()
        Dim newLayoutSignature As String = BuildSliderLayoutSignature()

        If newLayoutSignature = _LastSliderLayoutSignature AndAlso TableLayoutPanel4.Controls.Count > 0 Then
            UpdateExistingSliderControls()
            Exit Sub
        End If

        TableLayoutPanel4.SuspendLayout()
        TableLayoutPanel4.Parent.SuspendLayout()

        Dim tlp As TableLayoutPanel = Me.TableLayoutPanel4
        Dim existingControls = tlp.Controls.Cast(Of Control)().ToList()
        tlp.Controls.Clear()
        For Each ctrl In existingControls
            ctrl.Dispose()
        Next
        tlp.RowStyles.Clear()
        tlp.RowCount = 0
        tlp.ColumnCount = 2
        tlp.ColumnStyles.Clear()
        tlp.AutoSize = True
        tlp.AutoSizeMode = AutoSizeMode.GrowAndShrink
        tlp.Dock = DockStyle.Top
        tlp.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        tlp.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))

        Dim visibleSliders = Selected_Preset.Sliders.
        Where(Function(pf) pf.Size = Selected_size).
        OrderBy(Function(pf) pf.Category, StringComparer.OrdinalIgnoreCase).
        ThenBy(Function(pf) pf.Name, StringComparer.OrdinalIgnoreCase).
        ToList()

        ' ⛔ UN ZAP NO TIENE PESO SMALL. La decision de zapear sale SIEMPRE de `Zap_Setting_Big`
        ' (`ResolveSlider` usa Zap_Setting_Big cuando el slider es zap y no es uv), asi que mover el
        ' control de un zap con el combo en Small no cambia nada de lo que se construye. Se deshabilita
        ' para que eso se vea, en vez de dejar un control que miente.
        Dim zapsSinPesoSmall As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If Selected_size = WM_Config.SliderSize.Small AndAlso Selected_Slider IsNot Nothing Then
            For Each sl In Selected_Slider.Sliders
                If sl.IsZap AndAlso Not sl.IsUV Then zapsSinPesoSmall.Add(sl.Nombre)
            Next
        End If

        For Each catName In visibleSliders.Select(Function(pf) pf.Category).Distinct(StringComparer.OrdinalIgnoreCase)
            Dim sliderNames As List(Of PresetSlider_Class) =
            visibleSliders.Where(Function(pf) pf.Category.Equals(catName, StringComparison.OrdinalIgnoreCase)).ToList()

            Dim hdrRow As Integer = tlp.RowCount
            tlp.RowCount += 1
            tlp.RowStyles.Add(New RowStyle(SizeType.Absolute, 20))

            Dim lblCat As New Label With {
            .Text = catName,
            .Font = New Font(tlp.Font, FontStyle.Bold),
            .AutoSize = False,
            .Height = 20,
            .Dock = DockStyle.Fill,
            .TextAlign = ContentAlignment.MiddleCenter,
            .Margin = New Padding(0)
        }

            tlp.Controls.Add(lblCat, 0, hdrRow)
            tlp.SetColumnSpan(lblCat, 2)

            Dim osRange = WM_Config.GetOsSliderRange()

            For Each slideName In sliderNames
                Dim initValue As Double = CDbl(slideName.Value)

                Dim row As Integer = tlp.RowCount
                tlp.RowCount += 1
                tlp.RowStyles.Add(New RowStyle(SizeType.Absolute, 28))

                Dim lbl As New Label With {
                .Text = slideName.DisplayName,
                .AutoSize = False,
                .Height = 28,
                .Dock = DockStyle.Fill,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Margin = New Padding(0)
            }
                tlp.Controls.Add(lbl, 0, row)

                Dim tb As New FO4_Base_Library.TinySliderTextBox With {
                .Minimum = osRange.Min,
                .Maximum = osRange.Max,
                .AllowExtremeValues = True,
                .DisplayFormat = "0\%",
                .SmallChange = 1.0R,
                .LargeChange = 10.0R,
                .Value = initValue,
                .Height = 28,
                .Dock = DockStyle.Fill,
                .Margin = New Padding(0),
                .Tag = slideName.Name
            }

                If initValue < osRange.Min OrElse initValue > osRange.Max Then
                    tb.BackColor = Color.LightYellow
                End If

                ' Zap con el combo en Small: el control no puede cambiar nada, se muestra apagado.
                If zapsSinPesoSmall.Contains(slideName.Name) Then
                    tb.Enabled = False
                    lbl.ForeColor = Color.Gray
                End If

                AddHandler tb.ValueChanged, AddressOf DynamicPresetTrackBar_Scroll
                AddHandler tb.DragEnded, AddressOf DynamicPresetTrackBar_MouseUp

                tlp.Controls.Add(tb, 1, row)
            Next
        Next

        TableLayoutPanel4.ResumeLayout()
        TableLayoutPanel4.Parent.ResumeLayout()

        _LastSliderLayoutSignature = newLayoutSignature
    End Sub

    Private WithEvents PresetscrollTimer As New Timer() With {.Interval = 500, .Enabled = False}
    Private pendingValuePreset As Boolean = False
    Private Sub PresetscrollTimer_Tick(sender As Object, e As EventArgs) Handles PresetscrollTimer.Tick
        If pendingValuePreset Then
            Habilita_Preset_Botones(True)
            Process_render_Changes(False)
            pendingValuePreset = False
        End If
    End Sub

    Private Sub Lee_Zaps()
        ListView2.Items.Clear()
        ' Lee Zap
        For Each sl In Selected_Slider.Sliders
            If sl.IsZap OrElse sl.IsManoloFix Then
                Dim tipo As String = "Zap"
                If sl.IsManoloFix Then tipo = "Fix"
                ListView2.Items.Add(New ListViewItem({sl.Nombre, tipo}) With {.Name = sl.Nombre, .Tag = sl})
            End If
        Next
    End Sub
    Private Sub MarcaBones()
        For Each it As ListViewItem In ListView1.Items
            it.ForeColor = Color.Gray
            it.SubItems(1).Text = "None"
        Next
        Dim j As Integer
        For i = 0 To Selected_Shape.RelatedBones.Count - 1
            Dim bonIt = ListView1.Items.Find(Selected_Shape.RelatedBones(i).Name.String, False).FirstOrDefault
            j = i
            ' Per-bone vertex count via polymorphic ShapeSkinningData (flat 4-slot per-vertex
            ' layout).  Hides the BSTriShape inline VertexData/SSE split AND works uniformly
            ' for NiTriShape family (reads NiSkinData).  One vertex counts once even if it
            ' has bone j in multiple slots (matches the original "Contains" semantics).
            Dim vert As Integer = 0
            Dim vertSkin = Selected_Shape.IR_Geometry?.GetSkinning()
            If vertSkin.HasValue Then
                Dim sk = vertSkin.Value
                Dim wpvV As Integer = If(sk.WeightsPerVertex > 0, sk.WeightsPerVertex, 4)
                If sk.BoneIndices IsNot Nothing Then
                    For vi = 0 To sk.VertexCount - 1
                        Dim baseIdx = vi * wpvV
                        For s = 0 To wpvV - 1
                            If sk.BoneIndices(baseIdx + s) = CByte(j And &HFF) Then
                                vert += 1
                                Exit For
                            End If
                        Next
                    Next
                End If
            End If

            If Not IsNothing(bonIt) Then
                bonIt.SubItems(1).Text = vert.ToString
                bonIt.ForeColor = Color.Blue
            End If
        Next
    End Sub

    Private Selected_size As WM_Config.SliderSize

    ''' <summary>
    ''' Resolves the effective slider size for the current game.
    ''' FO4: Default is Default (fallback to Big handled at preset lookup).
    ''' SSE: Default IS Big (SSE presets don't use Default). Small only when explicit.
    ''' </summary>
    Private Shared Function EffectiveSize(size As WM_Config.SliderSize) As WM_Config.SliderSize
        If Config_App.Current.Game = Config_App.Game_Enum.Skyrim AndAlso size = WM_Config.SliderSize.Default Then
            Return WM_Config.SliderSize.Big
        End If
        Return size
    End Function

    Public Sub Lee_Edit(Seleccion As SliderSet_Class, Preset As String, Pose As String)
        ComboBoxAllXYZ.SelectedIndex = 1
        Dim selectionLoadContext = ProjectLoadContext.CreateInteractive()
        If OSP_Project_Class.Load_and_CHeck_Project(Seleccion, selectionLoadContext) = False OrElse OSP_Project_Class.Load_and_Check_Shapedata(Seleccion, selectionLoadContext) = False Then Exit Sub
        ' Work on a clone so Cancel leaves the original untouched
        _OriginalSlider = Seleccion
        Dim cloneNode = Seleccion.ParentOSP.xml.ImportNode(Seleccion.Nodo.Clone, True)
        Dim clone As New SliderSet_Class(cloneNode, Seleccion.ParentOSP)
        Dim cloneLoadContext = ProjectLoadContext.CreateInteractive()
        If OSP_Project_Class.Load_and_CHeck_Project(clone, cloneLoadContext) = False OrElse OSP_Project_Class.Load_and_Check_Shapedata(clone, cloneLoadContext) = False Then Exit Sub
        clone.BypassDiskShapeDataLoad = True
        CheckBoxZappedShapes.Checked = clone.KeepZappedShapes
        CheckBoxPreventMorph.Checked = clone.PreventMorphFile
        CheckBoxGenweight.Checked = clone.GenWeights
        Label34.Visible = CheckBox2.Checked AndAlso Config_App.Current.Game = Config_App.Game_Enum.Skyrim
        ComboBoxSize.SelectedIndex = WM_Config.Current.Bodytipe
        Selected_size = EffectiveSize(WM_Config.Current.Bodytipe)
        Selected_Slider = clone
        _msnAlAbrir = clone.Shapes.ToDictionary(Function(s) s, Function(s) s.RelatedMaterial?.material?.ModelSpaceNormals)
        ComboBoxPresets.Items.Clear()
        ComboBoxPoses.Items.Clear()
        ComboBoxPresets.Items.AddRange(WM_SliderPresets.Presets.Select(Function(pf) pf.Key).Order.ToArray)
        ComboBoxPoses.Items.AddRange(WM_SliderPresets.Poses.Select(Function(pf) pf.Key).Order.ToArray)
        ' Ola 7g (p7e-10): sin presets (la carpeta SliderPresets de BodySlide vacia) la lista queda vacia y sin seleccion, y
        ' Actualiza_Preset deja cada slider en su valor por defecto.
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, cases 17 and 19): HEAD's selection - FindString (a prefix, any case) and index 0
        ' when it finds nothing (ArgumentOutOfRangeException on an empty list).
        If WM_RenderExtensions.GateMutantOn("g7-presets-findstring") Then
            Dim idxG = ComboBoxPresets.FindString(Preset)
            Dim idxG2 = ComboBoxPoses.FindString(Pose)
            If idxG <> -1 Then ComboBoxPresets.SelectedIndex = idxG Else ComboBoxPresets.SelectedIndex = 0
            If idxG2 <> -1 Then ComboBoxPoses.SelectedIndex = idxG2 Else ComboBoxPoses.SelectedIndex = 0
        Else
#End If
        ComboBoxPresets.SeleccionarExactoOPrimero(Preset)
        ComboBoxPoses.SeleccionarExactoOPrimero(Pose)
#If DEBUG Then
        End If
#End If
        Actualiza_Preset()
        SingleBoneCheck.Checked = EditPreviewControl.Model.SingleBoneSkinning
        If IsNothing(Selected_Slider) Then
            OutDirTextbox.Text = ""
            OutFilTextbox.Text = ""
            MaterialPathTextbox.Text = ""
            TextBox2.Text = ""
            ComboBoxShapes.Items.Clear()
            ComboBoxMaterials.Items.Clear()
            HHNumericUpDown.Value = 0
            ButtonRemovePhysics.Enabled = False
            ButtonRemoveSHape.Enabled = False
            ButtonRenameShape.Enabled = False
            ButtonCancel.Enabled = False
            ButtonSave.Enabled = False
            ButtonMatSave.Enabled = False
            ButtonMatSaveAs.Enabled = False
            ButtonMatCancel.Enabled = False
            ButtonMatLoad.Enabled = False
            bones_list.Clear()
            Button7.Enabled = False
        Else
            Lee_Bones()
            OutDirTextbox.Text = Selected_Slider.OutputPathValue
            TextBox2.Text = Selected_Slider.DescriptionValue
            Button7.Enabled = OutDirTextbox.Text.Correct_Path_Separator.Contains("ManoloCloned\", StringComparison.OrdinalIgnoreCase)
            OutFilTextbox.Text = Selected_Slider.OutputFileValue
            ComboBoxShapes.Items.Clear()
            ComboBoxMaterials.Items.Clear()
            ComboBoxShapes.Items.AddRange(Selected_Slider.Shapes.Select(Function(pf) pf.Nombre).ToArray)
            If ComboBoxShapes.Items.Count > 0 Then Selected_Shape = Selected_Slider.Shapes(0)
            SetHHSpinner(Selected_Slider.HighHeelHeight)
            ButtonRemovePhysics.Enabled = Selected_Slider.HasPhysics
            ButtonRemoveSHape.Enabled = ComboBoxShapes.Items.Count > 1
            ButtonRenameShape.Enabled = ComboBoxShapes.Items.Count > 0
            ButtonCancel.Enabled = False
            ButtonSave.Enabled = False
            ButtonMatSave.Enabled = False
            ButtonMatSaveAs.Enabled = False
            ButtonMatCancel.Enabled = False
            ButtonMatLoad.Enabled = True
        End If
        Habilita_Zap_Buttons()
        _Editando = False
    End Sub
    Private Sub ComboBoxShapes_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxShapes.SelectedIndexChanged
        ' By position: the list is Selected_Slider.Shapes, in order, and two of them can have one name.
        Selected_Shape = Selected_Slider.Shapes(ComboBoxShapes.SelectedIndex)

        RenderCheckWeights.Checked = Selected_Shape.ShowWeight
        RenderCheckcolors.Checked = Selected_Shape.IR_Geometry.HasVertexColors
        RenderCheckMasks.Checked = Selected_Shape.ShowMask
        RenderCheckTexture.Checked = Selected_Shape.ShowTexture
        RenderCheckWireframe.Checked = Selected_Shape.Wireframe
        RenderCheckZap.Checked = Selected_Shape.ApplyZaps
        RenderCheckHide.Checked = Selected_Shape.RenderHide
        ' VertexColors toggle: enable only when the NIF shape actually has them.
        ' Don't override .Checked — the user's preference is preserved even when disabled.
        Dim hasVtxColors = Selected_Shape.RelatedNifShape IsNot Nothing AndAlso Selected_Shape.IR_Geometry.HasVertexColors
        RenderCheckVertexColors.Enabled = hasVtxColors
        RenderCheckVertexColors.Checked = Selected_Shape.ShowVertexColor
        ColorComboBox1.SelectedColor = Selected_Shape.Wirecolor
        TrackBar1.Value = Math.Max(0R, Math.Min(1.0R, CDbl(Selected_Shape.WireAlpha)))
        ButtonRemoveSHape.Enabled = ComboBoxShapes.Items.Count > 1
        ButtonRenameShape.Enabled = ComboBoxShapes.Items.Count > 0
        Habilita_Mask_Buttons()
        AnotarBloques()
        Lee_Materials()
        Update_Grayscale()
        MarcaBones()
        MuestraDesplazamientoDelEsqueleto()
    End Sub

    ''' <summary>B2 (user decision 22-dec-2026, «show the datum, no notice»): «Skeleton offset: n u» for the selected shape - how far the chosen
    ''' skeleton moves it from the bind pose its file declares (SkinningHelper.DesplazamientoDelEsqueletoDe, computed each time it is shown: on a
    ''' selection and on each load, PreviewControl.GeometriaCargada - every edit that writes the shape's vertices, weights or bones reloads it, so
    ''' nothing is left stale); empty for a shape with no skin of its file or not drawn yet. No threshold, no colour.</summary>
    Private Sub MuestraDesplazamientoDelEsqueleto()
        Dim texto = ""
        If Selected_Shape IsNot Nothing AndAlso EditPreviewControl?.Model?.meshes IsNot Nothing Then
            For Each m In EditPreviewControl.Model.meshes
                If m?.MeshData Is Nothing OrElse m.MeshData.Shape IsNot Selected_Shape Then Continue For
                Dim d = SkinningHelper.DesplazamientoDelEsqueletoDe(m.MeshData.Shape, m.MeshData.Meshgeometry, EditPreviewControl.Intent?.SkeletonResolver?.ResolveFor(m.MeshData.Shape))
                If d.HasValue Then texto = $"Skeleton offset: {d.Value.ToString("G4", Globalization.CultureInfo.InvariantCulture)} u"
                Exit For
            Next
        End If
        LabelSkeletonOffset.Text = texto
    End Sub
    ''' <summary>Lee_Materials is filling the list: its selection is the material the shape has, not another one the user chose.</summary>
    Private _leyendoMateriales As Boolean = False

    Private Sub Lee_Materials()
        _leyendoMateriales = True
        Try
            LlenarMateriales()
        Finally
            _leyendoMateriales = False
        End Try
    End Sub

    Private Sub LlenarMateriales()
        Dim idx As Integer
        Dim prefix = MaterialsPrefix
        ComboBoxMaterials.Items.Clear()
        If Not IsNothing(Selected_Shape) Then

            Dim relativeMaterialPath As String = FO4UnifiedMaterial_Class.CorrectMaterialPath(Selected_Shape.RelatedMaterial.path).StripPrefix(prefix)
            Dim path As String = IO.Path.GetDirectoryName(relativeMaterialPath).Correct_Path_Separator
            Dim fil As String = IO.Path.GetFileName(relativeMaterialPath)
            Dim ext As String = IO.Path.GetExtension(fil)
            Dim pathtxt = prefix + path
            If pathtxt.EndsWith("\"c) Then pathtxt = pathtxt.Substring(0, pathtxt.Length - 1)
            Dim archivos As String() = If(fil = "", Array.Empty(Of String)(), FilesDictionary_class.GetFileNamesInDirectory(pathtxt, New String() {ext}))
            idx = Array.FindIndex(archivos, Function(a) String.Equals(a, fil, StringComparison.OrdinalIgnoreCase))
            If idx = -1 Then
                ' No material file, or one that is not there: what the shape has is what its block gives, under the name the NIF carries (GetRelatedMaterial).
                ' Choosing another file of that folder would give it to the shape.
                MaterialPathTextbox.Text = prefix
                ComboBoxMaterials.Items.Add("Embedded")
                ComboBoxMaterials.SelectedIndex = 0
                Exit Sub
            End If
            MaterialPathTextbox.Text = pathtxt
            ComboBoxMaterials.Items.AddRange(archivos)
            ComboBoxMaterials.SelectedIndex = idx
        End If
    End Sub
    Private Sub AnotarBloques()
        _bloquesAnotados = Selected_Slider.NIFContent.AnotarBloques(Selected_Shape.RelatedNifShape)
    End Sub

    ''' <summary>E3 (decision del usuario, 22-dic): un bloque que pasa a SkinTint o HairTint y nunca tuvo color de ese tipo empieza en gris medio, el
    ''' neutro con el que se lee un material sin tinte (Create_From_Shader). Va en el BLOQUE y antes de releer el material: puesto en el
    ''' material quedaria como una edicion sin guardar.</summary>
    Private Sub PonerTinteInicial(bloque As BSLightingShaderProperty, anterior As NiflySharp.Enums.BSLightingShaderType)
        _conTinte.Add((bloque, anterior))
        If Not _conTinte.Add((bloque, bloque.ShaderType_SK_FO4)) AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-grey-always") Then Return
        Dim gris As New NiflySharp.Structs.Color3(128 / 255.0F, 128 / 255.0F, 128 / 255.0F)
        Select Case bloque.ShaderType_SK_FO4
            Case NiflySharp.Enums.BSLightingShaderType.SkinTint : bloque.SkinTintColor = gris
            Case NiflySharp.Enums.BSLightingShaderType.HairTint : bloque.HairTintColor = gris
        End Select
    End Sub

    Private Sub PropertyGrid1_PropertyValueChanged(s As Object, e As PropertyValueChangedEventArgs) Handles PropertyGrid1.PropertyValueChanged
        Dim oldTexture As String = TryCast(e.OldValue, String)
        Dim newTexture As String = Nothing

        If e.ChangedItem IsNot Nothing Then
            newTexture = TryCast(e.ChangedItem.Value, String)
        End If
        ' Leida ahora: la relectura del material de mas abajo reemplaza las filas de la grilla.
        Dim propiedad = e.ChangedItem?.Label

        If oldTexture IsNot Nothing OrElse newTexture IsNot Nothing Then
            If oldTexture IsNot Nothing Then
                EditPreviewControl.Model.CleanSingleTexture(oldTexture)
            End If

            If newTexture IsNot Nothing Then
                EditPreviewControl.Model.CleanSingleTexture(newTexture)
            End If
        End If

        ' Shader type (user decision 19-oct (d)). With a Fallout 4 material file applied the type IS the cascade of the material's
        ' flags: the setter (FO4UnifiedMaterial_Class.NifShaderType) moved them with its plan; the dialog lists that same plan
        ' (UltimoAjusteDeTipo) and No undoes it exactly (DeshacerUltimoAjusteDeTipo). Without a file (or in Skyrim) it is the NIF
        ' block's own field: confirm, or revert, as before. On Yes the block gets the type and the bits that decide it, from the
        ' library's single writer (EscribirTipoEnBloque).
        If e.ChangedItem IsNot Nothing AndAlso e.ChangedItem.Label = "NifShaderType" Then
            If Selected_Material.ArchivoFo4Aplicado() Then
                Dim plan = Selected_Material.UltimoAjusteDeTipo()
                Dim cambios = If(plan.Count = 0, "no flag changes",
                                 String.Join(", ", plan.Select(Function(c) $"{c.Nombre}: {If(c.Despues, "on", "off")}")))
                If MsgBox("With a material file, the shader type is the result of the material's flags." & vbCrLf &
                           "This change sets: " & cambios & "." & vbCrLf &
                           "Do you want to apply this change?",
                           vbYesNo + vbExclamation, "ShaderType Change") = MsgBoxResult.No Then
                    Selected_Material.DeshacerUltimoAjusteDeTipo()
                    PropertyGrid1.Refresh()
                    Exit Sub
                End If
            ElseIf MsgBox("ShaderType is stored in the NIF shader, not in the material file." & vbCrLf &
                           "Do you want to apply this change?",
                           vbYesNo + vbExclamation, "ShaderType Change") = MsgBoxResult.No Then
                Selected_Material.NifShaderType = CType(e.OldValue, NiflySharp.Enums.BSLightingShaderType)
                PropertyGrid1.Refresh()
                Exit Sub
            End If
            Dim bslsp = TryCast(Selected_Shape.RelatedNifShader, BSLightingShaderProperty)
            If bslsp IsNot Nothing Then
                _flagsPorTipo((bslsp, bslsp.ShaderType_SK_FO4)) = FO4UnifiedMaterial_Class.FlagsDelBloqueSse(bslsp)
                Dim tenia As ULong = 0UL, loTuvo = _flagsPorTipo.TryGetValue((bslsp, Selected_Material.NifShaderType), tenia)
                If WM_RenderExtensions.GateMutantOn("e3-mark-not-returned") Then loTuvo = False
                Selected_Material.EscribirTipoEnBloque(Selected_Slider.NIFContent, bslsp, flagsConEseTipo:=If(loTuvo, tenia, New ULong?()))
            End If
            If bslsp IsNot Nothing AndAlso Not Selected_Material.ArchivoFo4Aplicado() Then
                ' rev-56: el color inicial va en TODO cambio de tipo, tambien con otra edicion sin guardar: esa edicion se puede deshacer a mano, y Save
                ' lee entonces el color del bloque.
                If MaterialLimpio OrElse Not WM_RenderExtensions.GateMutantOn("ed10-grey-only-clean") Then PonerTinteInicial(bslsp, CType(e.OldValue, NiflySharp.Enums.BSLightingShaderType))
                ' E3 (23-dic): parte del material se LEE del tipo del bloque (Facegen, Hair, SkinTint, el color, la escala del entorno): se relee, como al
                ' elegir otra shape y volver. Con ediciones sin guardar no, porque releer las descarta: lo relee lo que las resuelva («Save as», Cancel, Save).
                If MaterialLimpio AndAlso ComboBoxMaterials.SelectedIndex <> -1 AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-type-not-reread") AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-type-as-before") Then
                    Lee_Comboselected_Material(Path.Combine(MaterialPathTextbox.Text, ComboBoxMaterials.SelectedItem).Correct_Path_Separator)
                End If
            End If
            PropertyGrid1.Refresh()
        End If

        ' E6, E7 (23-dic): la transparencia editada va al bloque en el acto (EscribirAlphaEditada).
        If propiedad IsNot Nothing AndAlso FO4UnifiedMaterial_Class.AlphaStatePropertyNames.Values.Contains(propiedad) AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-alpha-not-written") Then
            Selected_Material.EscribirAlphaEditada(propiedad, Selected_Shape.RelatedNifShape, Selected_Slider.NIFContent)
        End If

        Update_Grayscale()
        Iniciado_Edit()

        If propiedad = "ModelSpaceNormals" Then
            ' The full reload is all of it (E9, 23-dic): it reads the normals and tangents again, recalculates them only with «Recalculate normals» on and
            ' fills the buffers. The recalculation that followed it ran on every shape with the box off too.
            Process_render_Changes(True)
#If DEBUG Then
            ' WmMismaEscenaGate --mode editor-errors [e9 normals]: the recalculation after the reload.
            If Not WM_RenderExtensions.GateMutantOn("ed10-msn-recalculated") Then Return
            For Each mesh In EditPreviewControl.Model.meshes
                If Not IsNothing(mesh.MeshData.Meshgeometry) AndAlso mesh.MeshData.Meshgeometry.Vertices IsNot Nothing Then
                    Dim vertCount = mesh.MeshData.Meshgeometry.Vertices.Length
                    mesh.MeshData.Meshgeometry.dirtyVertexIndices.MarcarTodos(vertCount)
                    Array.Fill(mesh.MeshData.Meshgeometry.dirtyVertexFlags, True)
                    RecalcTBN.RecalcularParaShape(mesh.MeshData.Meshgeometry, mesh.MeshData.Shape, Config_App.Current.Setting_TBN)
                    mesh.UpdateSkinBuffers_GL()
                End If
            Next
            EditPreviewControl.RefreshRender()
#End If
        Else
            ' Non-MSN material property change — only textures need reprocess
            EditPreviewControl.ForceRerender(RenderDirtyFlags.Textures)
        End If
    End Sub
    Private Sub RequestPreviewRedraw()
        If IsNothing(EditPreviewControl) Then Exit Sub
        EditPreviewControl.RefreshRender()
    End Sub

    Private Sub RequestPreviewRebucketAndRedraw()
        If IsNothing(EditPreviewControl) Then Exit Sub
        If IsNothing(EditPreviewControl.Model) Then Exit Sub

        EditPreviewControl.Model.MarkRenderBucketsDirty()
        EditPreviewControl.RefreshRender()
    End Sub
    Private Sub GrayScaleTrackbar1_ValueChanged(sender As Object, e As EventArgs) Handles GrayScaleTrackbar1.ValueChanged
        If _SuppressTrackbarEvent Then Exit Sub
        Dim newScale = GrayScaleTrackbar1.Setvalue
        If FO4UnifiedMaterial_Class.AreEquivalentGrayscaleScale(Selected_Material.GrayscaleToPaletteScale, newScale, Selected_Material.GreyscaleTexture) Then Exit Sub
        Selected_Material.GrayscaleToPaletteScale = newScale
        Iniciado_Edit()
        EditPreviewControl.ForceRerender(RenderDirtyFlags.Textures)
    End Sub
    Private Sub Update_Grayscale()
        _SuppressTrackbarEvent = True
        Try
            If Selected_Material.GreyscaleTexture <> "" AndAlso Not IsNothing(GrayscaleBMP_Rotated) Then
                GrayScaleTrackbar1.BackgroundImage = GrayscaleBMP_Rotated
                GrayScaleTrackbar1.Maximum = GrayscaleBMP_Rotated.Width
                GrayScaleTrackbar1.Value = FO4UnifiedMaterial_Class.ScaleToGrayscaleSlot(Selected_Material.GrayscaleToPaletteScale, GrayscaleBMP_Rotated.Width)
                GrayScaleTrackbar1.Enabled = Selected_Material.GrayscaleToPaletteColor
                ButtonMakeGradient.Enabled = False
            Else
                ButtonMakeGradient.Enabled = True
                GrayScaleTrackbar1.Maximum = 100
                GrayScaleTrackbar1.Value = 50
                GrayScaleTrackbar1.Enabled = False
                DisposeLastBitmap()
            End If
        Finally
            _SuppressTrackbarEvent = False
        End Try
    End Sub

    Private Sub ComboBoxMaterials_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxMaterials.SelectedIndexChanged
        If IsNothing(ComboBoxMaterials.SelectedItem) Then Exit Sub
        ButonMatBackToOriginal.Enabled = MaterialPathTextbox.Text.Contains("ManoloCloned\", StringComparison.OrdinalIgnoreCase)
        Lee_Comboselected_Material(Path.Combine(MaterialPathTextbox.Text, ComboBoxMaterials.SelectedItem).Correct_Path_Separator)
        If Not _leyendoMateriales Then Iniciado_Edit()
    End Sub
    ''' <summary>Reads the material of the chosen shape again and shows it. Whoever changes which one it is marks the project (Iniciado_Edit).</summary>
    Private Sub Lee_Comboselected_Material(fullpath As String)
        ' E10 (23-dic): releer el material descarta lo editado, tambien la transparencia que la grilla ya escribio en el bloque.
        If _bloquesAnotados IsNot Nothing AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-alpha-not-restored") Then Selected_Slider.NIFContent.ReponerAlpha(_bloquesAnotados)
        Selected_Material = New FO4UnifiedMaterial_Class
        Dim prefix = MaterialsPrefix
        Dim relativePath = fullpath.Correct_Path_Separator.StripPrefix(prefix)
        Dim isEmbedded = relativePath.Equals("Embedded", StringComparison.OrdinalIgnoreCase)
        If Not isEmbedded Then
            fullpath = FO4UnifiedMaterial_Class.CorrectMaterialPath(fullpath)
            relativePath = fullpath.StripPrefix(prefix)
        End If
        If IsNothing(Selected_Shape.RelatedNifShader) Then
            ' ⛔⛔ HELPER SHAPE: NO se le fabrica shader. Este camino es AUTOMATICO —abrir el editor
            ' auto-selecciona la shape 0, que encadena hasta aca sin que el usuario toque nada—, y
            ' fabricar aca dejaba el NIF del usuario con un shader que el motor SI dibuja: un proxy de
            ' colision de HDT-SMP pasaba a verse in-game. La unica via a un shader es el boton
            ' "Convert to renderable shape", a pedido explicito.
            ' ⛔ Exit Sub, NO seguir: dos lineas mas abajo se desreferencia RelatedNifShader sin guard.
            ' ⛔ ACOPLADO con ActualizarBotonesDeEdicion: esto deja Selected_Material en el New descartable de arriba,
            ' medio inicializado, y eso es seguro SOLO porque ActualizarBotonesDeEdicion deshabilita GroupBox1 a
            ' continuacion. Las dos mitades entran juntas o ninguna.
            ' De paso cubre RelatedNifShape Is Nothing: GetShader(null) devuelve null, y la linea de
            ' abajo lo desreferenciaba.
            PropertyGrid1.SelectedObject = Nothing
            ActualizarBotonesDeEdicion()
            Exit Sub
        End If
        Select Case Selected_Shape.RelatedNifShader.GetType
            Case GetType(BSLightingShaderProperty)
                If isEmbedded Then
                    Selected_Material.Create_From_Shader(Selected_Slider.NIFContent, Selected_Shape.RelatedNifShape, CType(Selected_Shape.RelatedNifShader, BSLightingShaderProperty))
                    Selected_Shape.RelatedMaterial.material = Selected_Material
                    Label6.Text = "None"
                    Label6.ForeColor = Color.FromKnownColor(KnownColor.DarkGray)
                    Exit Select
                End If
                Dim locBgsm As FilesDictionary_class.File_Location = Nothing
                If FilesDictionary_class.Dictionary.TryGetValue(fullpath, locBgsm) Then
                    Selected_Material.Deserialize(fullpath, GetType(BGSM), Selected_Shape.RelatedNifShape, Selected_Slider.NIFContent)
                    If locBgsm.IsLosseFile Then
                        Label6.Text = "Loose"
                        If fullpath.Contains("ManoloCloned", StringComparison.OrdinalIgnoreCase) Or fullpath.Contains("ManoloMods", StringComparison.OrdinalIgnoreCase) Then
                            Label6.ForeColor = Color.FromKnownColor(KnownColor.Blue)
                        Else
                            Label6.ForeColor = Color.FromKnownColor(KnownColor.Red)
                        End If
                    Else
                        Label6.Text = IO.Path.GetExtension(locBgsm.BA2File)
                        Label6.ForeColor = Color.FromKnownColor(KnownColor.Brown)
                    End If
                    Selected_Shape.RelatedMaterial.path = relativePath
                    Selected_Shape.RelatedMaterial.material = Selected_Material
                End If
            Case GetType(BSEffectShaderProperty)
                If isEmbedded Then
                    Selected_Material.Create_From_Shader(Selected_Slider.NIFContent, Selected_Shape.RelatedNifShape, CType(Selected_Shape.RelatedNifShader, BSEffectShaderProperty))
                    Selected_Shape.RelatedMaterial.material = Selected_Material
                    Label6.Text = "None"
                    Label6.ForeColor = Color.FromKnownColor(KnownColor.DarkGray)
                    Exit Select
                End If
                Dim locBgem As FilesDictionary_class.File_Location = Nothing
                If FilesDictionary_class.Dictionary.TryGetValue(fullpath, locBgem) Then
                    Selected_Material.Deserialize(fullpath, GetType(BGEM), Selected_Shape.RelatedNifShape, Selected_Slider.NIFContent)
                    If locBgem.IsLosseFile Then
                        Label6.Text = "Loose"
                    Else
                        Label6.Text = IO.Path.GetExtension(locBgem.BA2File)
                    End If
                    Selected_Shape.RelatedMaterial.path = relativePath
                    Selected_Shape.RelatedMaterial.material = Selected_Material
                End If
            Case Else
#If DEBUG Then
                Debugger.Break()
#End If
                Throw New Exception
        End Select


        PropertyGrid1.SelectedObject = Selected_Material
        If Not Selected_Material.TipoLoConstruyeSuJuego() Then
            MsgBox($"This shape's NIF has Shader Type {Selected_Material.NifShaderType}, which the game does not build: its loader creates no material for it and cannot load the shape." & vbCrLf &
                   "The value is kept as it is. Choose a valid type in ShaderType to fix it.",
                   vbOKOnly + vbExclamation, "ShaderType")
        End If
        Update_Grayscale()
        EditPreviewControl.ForceRerender(RenderDirtyFlags.Textures)
        ActualizarBotonesDeEdicion()
    End Sub
    Private Sub CheckBox2_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBox2.CheckedChanged
        PropertyGrid1.Enabled = CheckBox2.Checked And CheckBox2.Enabled
        Label34.Visible = CheckBox2.Checked AndAlso Config_App.Current.Game = Config_App.Game_Enum.Skyrim
    End Sub

    Private Sub CheckBox1_CheckedChanged(sender As Object, e As EventArgs) Handles RenderCheckTexture.CheckedChanged
        If Selected_Shape Is Nothing Then Exit Sub
        Selected_Shape.ShowTexture = RenderCheckTexture.Checked
        ColorComboBox1.Enabled = RenderCheckWireframe.Checked Or Not RenderCheckTexture.Checked
        RequestPreviewRedraw()
    End Sub

    Private Sub RenderCheckWireframe_CheckedChanged(sender As Object, e As EventArgs) Handles RenderCheckWireframe.CheckedChanged
        If Selected_Shape Is Nothing Then Exit Sub
        Selected_Shape.Wireframe = RenderCheckWireframe.Checked
        ColorComboBox1.Enabled = RenderCheckWireframe.Checked Or Not RenderCheckTexture.Checked
        TrackBar1.Enabled = RenderCheckWireframe.Checked
        RequestPreviewRebucketAndRedraw()
    End Sub

    Private Sub RenderCheckMasks_CheckedChanged(sender As Object, e As EventArgs) Handles RenderCheckMasks.CheckedChanged
        If Selected_Shape Is Nothing Then Exit Sub
        Selected_Shape.ShowMask = RenderCheckMasks.Checked
        Habilita_Mask_Buttons()
        RequestPreviewRedraw()
    End Sub
    Private Sub Habilita_Mask_Buttons()
        Dim enab = Selected_Shape.ShowMask
        ButtonMaskAll.Enabled = enab
        ButtonUnmaskAll.Enabled = enab
        ButtonInvertMask.Enabled = enab
        ButtonClickAll.Enabled = enab
        ButtonGrowMask.Enabled = enab
        ButtonShrinkMask.Enabled = enab
        ButtonMaskByBones.Enabled = enab
        ButtonUnmaskByBones.Enabled = enab
        Habilita_Zap_Buttons()
    End Sub

    Private Sub RenderCheckZap_CheckedChanged(sender As Object, e As EventArgs) Handles RenderCheckZap.CheckedChanged
        If Selected_Shape Is Nothing Then Exit Sub
        Selected_Shape.ApplyZaps = RenderCheckZap.Checked
        Process_render_Changes(False)

    End Sub

    Private Sub RenderCheckWeights_CheckedChanged(sender As Object, e As EventArgs) Handles RenderCheckWeights.CheckedChanged
        If Selected_Shape Is Nothing Then Exit Sub
        Selected_Shape.ShowWeight = RenderCheckWeights.Checked
        RequestPreviewRedraw()
    End Sub

    Private Sub CRenderCheckHide_CheckedChanged_1(sender As Object, e As EventArgs) Handles RenderCheckHide.CheckedChanged
        If Selected_Shape Is Nothing Then Exit Sub
        Selected_Shape.RenderHide = RenderCheckHide.Checked
        RequestPreviewRedraw()
    End Sub

    ''' <summary>Lo que hay en memoria quedo a medio escribir y no se puede volver atras: se descarta y se cierra el editor (Remove Physics, y la herramienta de capas cuando tampoco pudo volver a
    ''' como estaba). Cerrar es lo unico consistente: sin la shapedata, el primer Save del editor abierto revienta.</summary>
    Private Sub DescartaYCierra(motivo As String, titulo As String)
        ' ⛔ PRIMERO SE APAGA EL PREVIEW, DESPUES SE DESCARGA, Y RECIEN AHI SE HABLA.
        ' `MsgBox` corre un loop de mensajes anidado, asi que entre el `Clear()` del NIF y
        ' el `Close()` entra un WM_PAINT y el control dibuja contra shapedata ya liberada
        ' (`RelatedNifShape`/`RelatedMaterial` en Nothing). El propio `EditorControl_Closing`
        ' apaga `AllowMask`/`Enabled` ANTES de limpiar, y `RememberLoadedShapeDataSlot` se
        ' niega a evictar un sliderset en pantalla justo porque sus VBOs dependen de
        ' que la shapedata siga viva. Este camino la descargaba a mano, salteando esa red.
        ' ⛔ `BeginTeardown()`, NO `Enabled = False` NI `AllowMask` (copiando lo que hace
        ' `EditorControl_Closing` no alcanza): `OnPaint` (Render.vb) está gateado por
        ' `_isTearingDown OrElse IsDisposed OrElse Disposing` — ni `Enabled` ni `AllowMask`
        ' lo tocan, y en WinForms un control
        ' deshabilitado SIGUE recibiendo WM_PAINT. `BeginTeardown` levanta ese flag y ademas
        ' para el RenderTimer; su propio doc describe justo este caso ("paints queued by the
        ' safety-repaint heartbeat cannot drain mid-teardown"). Es idempotente, asi que el
        ' `Clean()` del cierre lo vuelve a llamar sin problema.
        If EditPreviewControl IsNot Nothing AndAlso Not EditPreviewControl.IsDisposed Then
            EditPreviewControl.BeginTeardown()
        End If
        Selected_Slider.UnloadShapeData(False)
        Selected_Slider.ShapeDataLoaded = False
        Selected_Slider.LastShapeDataSignature = ""
        MsgBox(motivo & Environment.NewLine & Environment.NewLine &
               "The mesh was left partially rewritten in memory and has been discarded. " &
               "The editor will close; reopen the project to continue from the saved data.",
               vbExclamation, titulo)
        ' Sin esto el cierre sale por Abort y `Open_Editor` NO llama a `selected.Reload(...)`:
        ' quedaria el DOM del .osp con las ediciones del usuario contra la shapedata vaciada,
        ' y el preview principal mostrando la malla vieja.
        ForzarRecargaAlCerrar = True
        Me.Close()
    End Sub

    Private Sub ButtonRemovePhysics_Click(sender As Object, e As EventArgs) Handles ButtonRemovePhysics.Click
        If MsgBox("This cant be undone, do you want to delete all physics", vbYesNo, "Remove Physics") = MsgBoxResult.Yes Then
            ' Weight collapse only makes sense for BSClothExtraData (FO4 and SSE vanilla Havok)
            If Selected_Slider.NIFContent.Blocks.Any(Function(b) b.GetType Is GetType(BSClothExtraData)) Then
                Dim report As String = ""
                If MsgBox("do you want to try to reweight vertices with physics to base skeleton", vbYesNo, "Remove Physics") = MsgBoxResult.Yes Then
                    ' ⛔ EL DESBORDE DE PALETA SALE POR `report`, NO COMO EXCEPCIÓN NO ATRAPADA.
                    ' `BoneInfluencePacker.PackPaletteIndex` tira `InvalidOperationException` en desborde
                    ' (malla de más de 256 huesos); sin este Try/Catch el botón pasa de "build OK con
                    ' binding mal" a reventar la app, esquivando el canal de error que este mismo bloque
                    ' ya tiene dos líneas abajo.
                    Dim okCollapse As Boolean
                    Try
                        okCollapse = PhysicsWeightCollapseHelper.TryCollapseInjectedWeightsAndExpandPaletteBeforeRemovingPhysics(Selected_Slider, report)
                    Catch ex As InvalidOperationException
                        ' ⛔ SOLO InvalidOperationException, que es la que tira `PackPaletteIndex` por
                        ' desborde de paleta. Un `Catch ex As Exception` se tragaba tambien
                        ' NullReference/IndexOutOfRange/OutOfMemory: un bug del helper se le mostraba al
                        ' usuario como "Reweight aborted: Object reference not set..." y la app seguia con
                        ' el NIF a MEDIO REESCRIBIR en memoria (el helper muta mientras avanza), listo
                        ' para que un Save posterior lo grabe.
                        okCollapse = False
                        report = If(String.IsNullOrEmpty(report), "", report & Environment.NewLine) &
                                 "Reweight aborted: " & ex.Message
                    End Try
                    If Not okCollapse Then
                        ' ⛔⛔ EL NIF EN MEMORIA QUEDA A MEDIO REESCRIBIR Y HAY QUE TIRARLO.
                        ' `TryCollapseInjectedWeightsInternal` aplica los planes EN BUCLE y cada
                        ' `ApplyShapeRewritePlan` MUTA: expande la paleta del skin, hace `SetSkinning`,
                        ' `UpdateBounds` y `UpdateSkinPartitions`. Si falla en la shape 2 de 3 —sea por
                        ' excepción o por el `Return False`— la shape 1 ya quedó colapsada, la 2 con la
                        ' paleta expandida y el skinning viejo, la 3 intacta, y la física todavía puesta.
                        ' Sin descartar este estado, el usuario aprieta OK y sigue trabajando sobre ese
                        ' Frankenstein, y un Save posterior lo graba.
                        ' No hay rollback en el helper, así que se usa el mecanismo que YA existe: marcar
                        ' la shapedata como no cargada fuerza que el próximo acceso la relea del disco y
                        ' descarte lo mutado. Es lo mismo que hace `Save_Shapedatas` en su epílogo.
                        ' ⛔ MARCAR NO ALCANZA: HAY QUE SOLTARLO ACÁ. `Load_and_Check_Shapedata` sí relee
                        ' con el flag en False, pero este formulario sólo entra por ahí al SELECCIONAR, en
                        ' `Lee_Edit`, así que hasta entonces seguiría apuntando al NIFContent
                        ' MUTADO y un Save inmediato lo grabaría. `UnloadShapeData` hace el `Clear()` del
                        ' NIF y suelta la referencia YA; el próximo acceso lo relee del disco.
                        ' ⛔⛔ SE DESCARTA **Y SE CIERRA EL EDITOR**. Descartar solo no alcanzaba y era peor:
                        ' `UnloadShapeData` deja `NIFContent` como un cascaron vacio, pero este modal sigue
                        ' abierto con `Selected_Slider`/`Selected_Shape` apuntando a el, y NADIE vuelve a
                        ' llamar `Load_and_Check_Shapedata` (`Lee_Edit` sólo corre al ABRIR). El primer gesto
                        ' posterior —un Save— hace `shap.RelatedMaterial.path` sobre Nothing y revienta con
                        ' NRE sin Try. O sea: la capa anterior grababa un Frankenstein y ésta lo cambiaba por
                        ' un crash. Ninguna de las dos es el arreglo.
                        ' Cerrar es lo único consistente: el NIF en memoria quedó a medio reescribir y no hay
                        ' rollback en el helper, así que la sesión de edición ya no es confiable. Al reabrir,
                        ' el proyecto se relee del disco intacto.
                        DescartaYCierra(report, "Remove Physics")
                        Exit Sub
                    End If
                End If
                Selected_Slider.NIFContent.RemoveBlocksOfType(Of BSClothExtraData)()
            End If
            ' SSE HDT-SMP sidecar XML — clear memory and delete loose copies (shapedata)
            If Not String.IsNullOrEmpty(Selected_Slider.PhysicsXmlContent) Then
                Selected_Slider.PhysicsXmlContent = Nothing
                Dim shapedataXml = IO.Path.ChangeExtension(Selected_Slider.SourceFileFullPath, ".xml")
                If IO.File.Exists(shapedataXml) Then IO.File.Delete(shapedataXml)
            End If
            Selected_Slider.InvalidateAllLookupCaches()
            Process_render_Changes(True)
            Lee_Bones()
            ButtonRemovePhysics.Enabled = False
            Iniciado_Edit()
        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles ButtonRemoveSHape.Click
        If Not ConfirmarDescarteDePreset() Then Exit Sub
        Dim removedIndex As Integer = ComboBoxShapes.SelectedIndex
        Selected_Slider.RemoveShape(Selected_Shape)
        If removedIndex >= 0 AndAlso removedIndex < ComboBoxShapes.Items.Count Then
            ComboBoxShapes.Items.RemoveAt(removedIndex)
        End If
        Selected_Slider.InvalidateAllLookupCaches()
        _LastBonesSignature = ""
        _LastSliderLayoutSignature = ""

        Actualiza_Preset()
        Lee_Bones()
        Process_render_Changes(True)

        If ComboBoxShapes.Items.Count > 0 Then
            ComboBoxShapes.SelectedIndex = Math.Min(removedIndex, ComboBoxShapes.Items.Count - 1)
        Else
            Selected_Shape = Nothing
            ComboBoxMaterials.Items.Clear()
        End If

        Iniciado_Edit()
    End Sub
    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles ButtonCancel.Click
        Finalizado_Edit()
        Close()
    End Sub
    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles ButtonSave.Click
        Try
            ' The heels field commits its text when its Value is read: one left halfway (empty, a lone sign) goes back to its last value, as on leaving it.
            Dim taconEscrito = HHNumericUpDown.Value
            If Revisa_Material() Then
            ' Check if ModelSpaceNormals changed for any shape — warn user before saving
            Dim msnChangedShapes = 0
            For Each shap In Selected_Slider.Shapes
                Dim currentMSN = shap.RelatedMaterial?.material?.ModelSpaceNormals
                Dim originalMSN As Boolean? = Nothing
                If _msnAlAbrir.TryGetValue(shap, originalMSN) AndAlso currentMSN IsNot Nothing AndAlso originalMSN IsNot Nothing AndAlso currentMSN <> originalMSN Then
                    msnChangedShapes += 1
                End If
            Next
            If msnChangedShapes > 0 Then
                If MsgBox("ModelSpaceNormals changed for " & msnChangedShapes.ToString & " shape(s). " &
                          "This affects how normals are stored in the NIF. Are you sure you want to save?",
                          vbYesNo + vbExclamation, "ModelSpaceNormals Changed") = MsgBoxResult.No Then
                    Exit Sub
                End If
            End If

            If Not Grabable AndAlso Selected_Slider.ParentOSP.IsManoloPack = False Then
                If MsgBox("This is not a Manolo Pack project, it is a source, are you sure you want to edit it", vbYesNo, "Warning - Source edit") = MsgBoxResult.No Then
                    Exit Sub
                End If
            End If
            ' ⛔⛔ EL EDITOR NO ESCRIBE N/T/B EN EL NIF. NI CON MSN NI SIN MSN.
            ' Las normales/tangentes recalculadas son para el BUILD, no para el editor: el editor guarda
            ' el proyecto, pero las N/T/B del NIF quedan COMO ESTABAN. (Alcance de lo que verifique: N/T/B.
            ' No estoy afirmando nada del resto de la geometria que escribe Save_As_Manolo.)
            ' La recarga del editor (`Process_render_Changes`, con «Recalculate normals» puesto) recalcula la copia de
            ' RENDER —los arrays del `SkinnedGeometry`— y ahi se queda; el unico write-back al NIF es
            ' `InjectNormalsToTrishape`, y sus llamadores legitimos son
            ' `SkinningHelper.InjectToTrishape`, `BuildingForm` y `MorphingHelper`: TODOS del
            ' camino de build. Desde aca no se llama, a proposito.
            ' ⛔ ACA HABIA UN BUCLE QUE DECIA INYECTARLAS Y NO LO HACIA: su guard era
            ' `Not IsNothing(mesh.MeshData.Meshgeometry)`, y como `SkinnedGeometry` es una Structure
            ' (SkinningHelper.vb) `IsNothing` la BOXEA y da siempre False ⇒ `Continue For` salteaba
            ' TODAS las mallas. O sea que el comportamiento correcto ya se venia dando, pero POR UN BUG
            ' y con un comentario que afirmaba lo contrario. Se elimino el bucle: la regla queda escrita
            ' en vez de emerger de un accidente. (Si alguna vez se quiere lo otro, es un cambio de BYTES
            ' del NIF y lo decide el usuario.)
            ' ⚠️ Hay otro `IsNothing` boxeado en el guard de `mesh.MeshData.Meshgeometry` (el que sigue
            ' con `AndAlso ....Vertices IsNot Nothing`), pero ALLI es inofensivo: la polaridad es la
            ' contraria y el guard real es ese `Vertices IsNot Nothing`. Se cita por el CODIGO y no por
            ' numero de linea a proposito: la cita anterior decia "linea 879" y ya apuntaba a otra cosa.

            ' Save_Shapedatas ya persiste el sidecar de tacones en el path canónico; la escritura
            ' extra que había acá apuntaba al mismo archivo con otra expresión (dos dueños del
            ' mismo path, que divergían en cuanto el nombre del fuente contenía ".nif").
            ' ⛔ SI NO SE ESCRIBIO LA SHAPEDATA, NO SE GRABA EL .osp NI SE MARCA COMO GUARDADO.
            ' `RepointLocalDatasTo` vive dentro del `If osdEscrito`, o sea que con False el DOM no quedó
            ' colapsado y el Save_Pack de abajo escribiría un .osp que no corresponde a lo que hay en disco.
            ' ⛔⛔ EL LOTE ABARCA LAS CINCO ETAPAS, Y POR ESO NACE ACA Y NO ADENTRO DE `Save_Shapedatas`:
            ' ese metodo escribe CUATRO archivos (.osd, .nif, .hht, .xml de SMP) pero el quinto —el `.osp`,
            ' que es el unico que hace consistente el colapso de los `.osd`— lo escribe `Save_Pack`, que es
            ' otro metodo. Un lote que naciera adentro de `Save_Shapedatas` confirmaria ANTES del `.osp` y
            ' dejaria justo el estado que este arreglo existe para evitar.
            Dim lote = BSA_BA2_Library_DLL.EscrituraEnElLugar.NuevoLote()
            Try
                If Not Selected_Slider.Save_Shapedatas(True, lote) Then
                    MsgBox("The project shapedata could not be written. Nothing was saved.", vbExclamation, "Save")
                    Exit Sub
                End If

            ' Promote the clone's node into the OSP document tree so Save_Pack persists XML changes
            ' ⛔ VA DESPUÉS DEL GUARDADO, NO ANTES. Estaba arriba de todo, y con el `Exit Sub` de recién
            ' eso dejaba el DOM A MEDIO PROMOVER: el nodo del clon ya adentro del documento, el de
            ' `_OriginalSlider` desprendido, nada escrito y el form todavía abierto. Si el usuario apretaba
            ' Cancel, el cierre sale por `DialogResult.Abort` y `Open_Editor` NO llama a `Reload`, así que
            ' el pack en memoria se quedaba con las ediciones que se le dijo al usuario que no se guardaron
            ' —y cualquier `Save_Pack_As` posterior sobre ese pack las escribía—.
            ' Verificado que moverlo es seguro: `Save_Shapedatas` no necesita el nodo adjunto
            ' (`RepointLocalDatasTo` itera `Sliders`/`Datas` del objeto, sin XPath sobre el documento);
            ' lo único que exige es ocurrir antes de `Save_Pack`.
            ' ⛔ El guard de nulos se conserva: tras un ReplaceChild el `.ParentNode` del nodo original da
            ' Nothing, y el `?.` que había sólo cubría `_OriginalSlider`, no `ParentNode`.
            ' ⚠️ HOY el segundo paso no se alcanza. Acá se llama `Save_Shapedatas(True)`, y con
            ' Overwrite=True su única salida False restante es `Not osdEscrito`, que exige
            ' `OSD_Class.Header Is Nothing` — imposible: se inicializa en la declaración y su única
            ' reasignación viene de ReadBytes. Desde este llamador `Save_Shapedatas` devuelve True o TIRA
            ' (los fallos de IO del .nif/.hht/.xml de SMP suben como excepción, no como False). El único
            ' llamador donde el False sí se dispara es `Agrega_Proyecto`, que pasa `OverwriteShapeFiles` y
            ' puede venir en False. El guard se conserva por CONTRATO, igual que el gate documentado en
            ' Save_Shapedatas.
            If _OriginalSlider IsNot Nothing AndAlso _OriginalSlider.Nodo IsNot Nothing AndAlso
               _OriginalSlider.Nodo.ParentNode IsNot Nothing Then
                _OriginalSlider.Nodo.ParentNode.ReplaceChild(Selected_Slider.Nodo, _OriginalSlider.Nodo)
            End If

                Selected_Slider.ParentOSP.Save_Pack(True, lote)
                ' ⛔ RECIEN ACA se confirman las cinco: el `.osp` ya esta en disco, asi que el proyecto es
                ' consistente. Hasta esta linea, cualquier fallo devuelve TODO.
                lote.Confirmar()
            Finally
                ' Si no se confirmo, deshace en orden inverso y NUNCA tira (taparia la excepcion real).
                lote.Dispose()
            End Try
            Finalizado_Edit()
            SavedTargetProject = True
            Close()
        End If
        ' ⛔⛔ ESTE `Catch` EXISTE PORQUE EL HANDLER PUEDE RECIBIR UNA EXCEPCION, y el comentario de mas
        ' arriba en este mismo metodo ya lo dice con todas las letras: «desde este llamador
        ' `Save_Shapedatas` devuelve True o TIRA (los fallos de IO del .nif/.hht/.xml de SMP suben como
        ' excepcion, no como False)». Un `Handles ButtonSave.Click` SIN `Try` deja salir esa excepcion del
        ' handler: la app se CIERRA a mitad del guardado, y el usuario pierde la sesion de edicion entera
        ' ademas del proyecto.
        '
        ' ⚠️ Y ESTO NO ES LA CURA COMPLETA, SE DICE EN VEZ DE SOBREVENDERLO. El guardado del editor va por
        ' ETAPAS: `Save_Shapedatas` colapsa los N `.osd` locales a UNO y RE-APUNTA el `.osp` en memoria
        ' ANTES de escribir el `.nif`, el `.hht` y el `.xml` de SMP; y el `.osp` —lo unico que hace
        ' consistente ese colapso— se escribe DESPUES, en `Save_Pack`, que es OTRO metodo. Un fallo en el
        ' medio deja el `.osd` UNIDO en disco y el `.osp` REPARTIDO, y con eso `FindCrossFileBlockNameClash`
        ' tira al cargar: el proyecto NO ABRE MAS. Caso real del corpus: "COR - CBBE Body Special" (SSE, 2
        ' `.osd` locales). Atrapar acá evita el cierre, no el estado mezclado.
        ' Lo que arregla el estado es el LOTE (`EscrituraEnElLugar.NuevoLote`): las escrituras del guardado
        ' como UNA unidad, y un fallo en cualquier etapa las devuelve TODAS. Cablear
        ' `Save_Shapedatas`+`Save_Pack` al lote exige un parametro `lote` atravesando `OSD_Class.Save_As`,
        ' `NifContent_Class.Save_As_Manolo_ConCopia` (FO4_Base_Library, COMPARTIDA), `SaveHighHeel` y
        ' `EscribirTextoUtf8` — cambio de dos repos, declarado en el reporte para secuenciar.
        Catch ex As Exception
            MsgBox("The project could not be saved: " & ex.Message & vbCrLf & vbCrLf &
                   "Some of the project's files may have been written and others not. " &
                   "If a previous version was kept next to them, its name ends in '" &
                   BSA_BA2_Library_DLL.EscrituraEnElLugar.SufijoCopia & "'.",
                   vbExclamation Or vbOKOnly, "Save")
        End Try
    End Sub
    Private Function Revisa_Material() As Boolean
        ' Define material
        Dim prefix = MaterialsPrefix
        For Each shap In Selected_Slider.Shapes
            ' ⛔ Sin BSShaderProperty no hay material que revisar ni que escribir: mas abajo se
            ' desreferencia RelatedNifShader, y SetRelatedMaterial TIRA sobre una shape sin shader.
            ' Se saltea CON LOG, nunca en silencio.
            If IsNothing(shap.RelatedNifShader) Then
                Dim nHelper = shap.Nombre
                Logger.LogLazy(Function() $"[HELPER] Revisa_Material saltea '{nHelper}': sin shader property (helper shape).")
                Continue For
            End If
            If IsNothing(shap.RelatedMaterial) Then Continue For
            ' ONE NEW material per shape: the material this shape's file (or its NIF block) gives, and nothing of the shape before it.
            ' pre-S7 (7-dic): it was one instance for the whole loop, and a fill kept state of the previous shape's (Skyrim SE: a lighting
            ' block's glossiness into an effect shape) - the false "Must save materials modification" that blocked the save
            ' (WmMismaEscenaGate --ola7g --sse [c1 particles save]). The library's fill is clean on reuse too (LimpiarEstadoDelShader).
            Dim TestChanges As New FO4UnifiedMaterial_Class
            Dim orig = FO4UnifiedMaterial_Class.CorrectMaterialPath(shap.RelatedMaterial.path).StripPrefix(prefix)
            ' E4 (23-dic): un archivo que no esta se lee del bloque, como en la carga (GetRelatedMaterial). El nombre queda en el NIF.
            Dim ext = Path.GetExtension(orig).ToLower
            If ext <> "" AndAlso Not MaterialResolver.IsMaterialFileResolvable(prefix + orig) AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-missing-file-empty") Then ext = ""
            Select Case ext
                Case ".bgem"
                    TestChanges.Deserialize(prefix + orig, GetType(BGEM), shap.RelatedNifShape, Selected_Slider.NIFContent)
                Case ".bgsm"
                    TestChanges.Deserialize(prefix + orig, GetType(BGSM), shap.RelatedNifShape, Selected_Slider.NIFContent)
                Case ""
                    Select Case shap.RelatedNifShader.GetType
                        Case GetType(BSEffectShaderProperty)
                            TestChanges.Create_From_Shader(Selected_Slider.NIFContent, shap.RelatedNifShape, CType(shap.RelatedNifShader, BSEffectShaderProperty))
                        Case GetType(BSLightingShaderProperty)
                            TestChanges.Create_From_Shader(Selected_Slider.NIFContent, shap.RelatedNifShape, CType(shap.RelatedNifShader, BSLightingShaderProperty))
                        Case Else
#If DEBUG Then
                            Debugger.Break()
#End If
                            Throw New Exception
                    End Select
            End Select
#If DEBUG Then
            ' WmMismaEscenaGate --ola7g [c1 particles save blocks]: the live material compared with a copy of itself (a check that can never
            ' ask to save) must die there - a real unsaved change of the material has to keep blocking the save.
            If WM_RenderExtensions.GateMutantOn("wm-revisa-compares-live") Then TestChanges = shap.RelatedMaterial.material.Clone()
#End If
            If shap.RelatedMaterial.material.AreEqualToMaterialFile(TestChanges) Then
                'Simplemente cambie el material (el shader type no cuenta: vive en el NIF, no en el archivo)
            ElseIf Not shap.RelatedMaterial.material.IsMaterialFileDirty() AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-reread-blocks-save") AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-type-as-before") Then
                ' E3, E5 (23-dic): sin ediciones sin guardar no hay nada que pedir: lo que cambio es de donde se lee (el bloque, o el archivo que
                ' otra shape guardo). La shape toma lo releido. CastShadows de un .bgem no esta en el archivo ni cuenta como edicion sin guardar: es el de la shape.
                If TestChanges.IsBGEM() AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-cast-shadows-dropped") Then TestChanges.CastShadows = shap.RelatedMaterial.material.CastShadows
                shap.RelatedMaterial.material = TestChanges
                If shap Is Selected_Shape Then
                    Selected_Material = TestChanges
                    PropertyGrid1.SelectedObject = Selected_Material
                End If
            Else
                ' Diagnóstico (no-op salvo Logger.Enabled): el material vivo difiere del reconstruido
                ' (disco=Deserialize / embedded=Create_From_Shader). Loguea QUÉ propiedad difiere —
                ' fileDiffs = excluyendo shader type (lo que dispara el error); allDiffs = todo.
                Dim _liveMat = shap.RelatedMaterial.material
                Dim _fresh = TestChanges
                Dim _shapeName = shap.Nombre
                Dim _matPath = shap.RelatedMaterial.path
                Logger.LogLazy(Function()
                                   Dim fileOnly = FO4UnifiedMaterial_Class.GetDifferences(_liveMat, _fresh, _liveMat.CamposSoloDelNif())
                                   Dim full = FO4UnifiedMaterial_Class.GetDifferences(_liveMat, _fresh)
                                   Dim fileParts = fileOnly.Select(Function(d) $"{d.PropertyName}(live={If(d.ValueA, "null")}|fresh={If(d.ValueB, "null")})")
                                   Dim allParts = full.Select(Function(d) $"{d.PropertyName}(live={If(d.ValueA, "null")}|fresh={If(d.ValueB, "null")})")
                                   ' Entradas de la resolución de wetness (por qué Resolved* difiere): wetness CRUDA +
                                   ' RootMaterialPath + Facegen + SkinTint. Si estas son iguales pero Resolved* difiere,
                                   ' el problema es el cache/estado externo, no el material.
                                   Dim wetIn = Function(m As FO4UnifiedMaterial_Class) _
                                       $"raw=[{m.WetnessControlSpecScale},{m.WetnessControlSpecPowerScale},{m.WetnessControlSpecMinvar},{m.WetnessControlEnvMapScale},{m.WetnessControlFresnelPower},{m.WetnessControlMetalness}] root='{m.RootMaterialPath}' Facegen={m.Facegen} SkinTint={m.SkinTint} type={m.NifShaderType}"
                                   Return $"[REVISA-MAT] shape={_shapeName} path='{_matPath}' fileDiffs=[{String.Join(", ", fileParts)}] allDiffs=[{String.Join(", ", allParts)}]" & vbCrLf &
                                          $"    LIVE  {wetIn(_liveMat)}" & vbCrLf &
                                          $"    FRESH {wetIn(_fresh)}"
                               End Function)
                MsgBox("Must save materials modification in " + shap.Nombre + " first", vbOKOnly + vbCritical, "Error")
                Return False
            End If
            Selected_Slider.NIFContent.SetRelatedMaterial(shap.RelatedNifShape)
        Next
        Return True
    End Function
    Private _SuppressHHEvent As Boolean = False

    ''' <summary>Clampea al rango del spinner. El valor del proyecto puede venir de un .hht o del
    ''' registro de HHS, que no están acotados, y WinForms tira ArgumentOutOfRangeException al
    ''' asignar Value fuera de [Minimum, Maximum] — reventaba con sólo ABRIR el editor.</summary>
    Private Function ClampHH(v As Decimal) As Decimal
        If v < HHNumericUpDown.Minimum Then Return HHNumericUpDown.Minimum
        If v > HHNumericUpDown.Maximum Then Return HHNumericUpDown.Maximum
        Return v
    End Function

    ''' <summary>Pinta el valor del proyecto en el spinner SIN tratarlo como edición del usuario: no
    ''' marca intención, no ensucia el proyecto y — clave — no escribe de vuelta el valor clampeado
    ''' ni redondeado a los decimales del control sobre el dato real.</summary>
    Private Sub SetHHSpinner(value As Double)
        Dim v As Decimal
        Try
            v = ClampHH(CDec(value))
        Catch
            v = 0D
        End Try
        _SuppressHHEvent = True
        Try
            HHNumericUpDown.Value = v
        Finally
            _SuppressHHEvent = False
        End Try
    End Sub

    Private Sub HHNumericUpDown_ValueChanged(sender As Object, e As EventArgs) Handles HHNumericUpDown.ValueChanged
        If IsNothing(Selected_Slider) Then Exit Sub
        If _SuppressHHEvent Then
            EditPreviewControl.Model.FloorOffset = -Selected_Slider.HighHeelHeight
            Exit Sub
        End If
        PonerTacon(HHNumericUpDown.Value)
    End Sub

    ''' <summary>The height as it is typed: the control gives its Value, and ValueChanged, only once the field is left. Value is not read here: reading it
    ''' commits the text and rewrites it under the cursor. A text that is no number yet leaves the height as it is (Save commits the field).</summary>
    Private Sub HHNumericUpDown_TextChanged(sender As Object, e As EventArgs) Handles HHNumericUpDown.TextChanged
        If IsNothing(Selected_Slider) OrElse _SuppressHHEvent Then Exit Sub
        Dim v As Decimal
        If Not Decimal.TryParse(HHNumericUpDown.Text, Globalization.NumberStyles.Number, Globalization.CultureInfo.CurrentCulture, v) Then Exit Sub
        v = ClampHH(v)
        ' the control writing the height the project already has, with its decimals: nothing typed
        If v = Math.Round(ClampHH(CDec(Selected_Slider.HighHeelHeight)), HHNumericUpDown.DecimalPlaces, MidpointRounding.AwayFromZero) Then Exit Sub
        PonerTacon(v)
    End Sub

    ''' <summary>The user's height, to the project and to the view.</summary>
    Private Sub PonerTacon(v As Decimal)
        Selected_Slider.HighHeelHeight = v
        ' Edición REAL: de acá en adelante el valor es INTENCIÓN — un 0 explícito incluido — y deja
        ' de poder ser movido por la autodetección en la próxima carga.
        Selected_Slider.HighHeelAuthored = True
        Iniciado_Edit()
        EditPreviewControl.Model.FloorOffset = -Selected_Slider.HighHeelHeight
        EditPreviewControl.RefreshRender()
    End Sub

    ' As they are typed, not on leaving the field: Save is off until the project is marked, and a click on it while it is off takes no focus from the field.
    Private Sub OutDirTextbox_TextChanged(sender As Object, e As EventArgs) Handles OutDirTextbox.TextChanged
        If IsNothing(Selected_Slider) OrElse Selected_Slider.OutputPathValue = OutDirTextbox.Text Then Exit Sub
        Selected_Slider.OutputPathValue = OutDirTextbox.Text
        Iniciado_Edit()
    End Sub

    Private Sub OutFilTextbox_TextChanged(sender As Object, e As EventArgs) Handles OutFilTextbox.TextChanged
        If IsNothing(Selected_Slider) OrElse Selected_Slider.OutputFileValue = OutFilTextbox.Text Then Exit Sub
        Selected_Slider.OutputFileValue = OutFilTextbox.Text
        Iniciado_Edit()
    End Sub
    ''' <summary>THE EDITOR'S ONE PREVIEW CONTROL (ola 7g round 2, p7g-05; D:\WinTmp\rc\memdbg\informe.md). Created ONCE, by this field
    ''' initializer - it has to exist before InitializeComponent ends: the designer's RadioButton1.Checked = True reaches
    ''' RadioButton1_CheckedChanged, which dereferences it; then CheckBoxRenderFloor in the constructor, Lee_Edit and the checkboxes
    ''' Open_Editor sets (SingleBoneCheck, RecalculateNormalsCheck) - and configured ONCE, by ConfigurarPreview right after
    ''' InitializeComponent, which puts it in Panel1. Released ONCE, by PreviewControl.Release in EditorControl_Closing.
    ''' <para>NOTHING RENDERS THROUGH IT BEFORE THE FORM IS SHOWN (ola 7g round 2f, r7g-05): in Panel1 of a form not shown yet it is
    ''' not Visible, and Update_Render and ForceRerender leave on Not Visible (WM_RenderExtensions) - Lee_Edit and those handlers only
    ''' set state. Its handle, its context and its programs are made when the form shows it (measured: no program set built and no
    ''' handle right before Open_Editor's ShowDialog).</para>
    ''' <para>It used to be replaced in Shown by a second control, the first one only quiesced (BeginTeardown) on the belief that it
    ''' "never had a GL context". It had one: in no parent it was Visible, so Lee_Edit rendered through it before the form was shown
    ''' (ComboBoxSize -&gt; Process_render_Changes -&gt; Update_Render -&gt; ClearUnreadable -&gt; ... -&gt; PreviewModel.Clean -&gt;
    ''' EnsureContextCurrent created its handle, its context and its programs - 3,776 in Debug, +1.77 GB), and as it was never in
    ''' Panel1.Controls nothing freed it: +1.7 GB per opening in Debug, measured.</para></summary>
    Private WithEvents EditPreviewControl As New PreviewControl

    ''' <summary>The configuration of EditPreviewControl, ONCE, right after InitializeComponent (the constructor), before Lee_Edit
    ''' fills the form (Lee_Edit renders nothing through it: the form is not shown yet, see the field). Docked into Panel1 (so the
    ''' form's own disposal reaches it too), the edit intent, the app's settings it reads and the mask brush. The floor reads the config
    ''' itself (FloorRenderer's facades); its geometry is built by its first draw, with the context current (FloorRenderer.Render: Rebuild while not Initialized): the
    ''' constructor has no GL context.</summary>
    Private Sub ConfigurarPreview()
        EditPreviewControl.Dock = DockStyle.Fill
        EditPreviewControl.Intent.DrawEngineSkippedForEditing = True   ' editing the project's shapes and materials (C2 v3 L5)
        Panel1.Controls.Add(EditPreviewControl)
        EditPreviewControl.Model.RecalculateNormals = Config_App.Current.Setting_RecalculateNormals
#If DEBUG Then
        ' WmMismaEscenaGate --ola7g [r2-8 box at open]: the Editor opens on the model's own value.
        If WM_RenderExtensions.GateMutantOn("editor-box-not-at-open") Then EditPreviewControl.Model.RecalculateNormals = True
#End If
        EditPreviewControl.AllowMask = True
        NumericMaskRadius.Value = EditPreviewControl.BrushRadiusPx
        ' (the floor is not copied: FloorRenderer reads it from the config every time; plan pre-S7+S7, PISO)
        ' raised on the thread that loads the geometry: the label is the form's
        AddHandler EditPreviewControl.GeometriaCargada, Sub(s, e)
                                                            If IsDisposed OrElse Not IsHandleCreated Then Return
                                                            BeginInvoke(Sub() MuestraDesplazamientoDelEsqueleto())
                                                        End Sub
        AddHandler EditPreviewControl.FloorToggled, Sub(s, enabled)
                                                        CheckBoxRenderFloor.Checked = enabled
                                                    End Sub
    End Sub

#If DEBUG Then
    ''' <summary>Ola 7g round 2 tester: the controls the mutant g7-shown-replacement leaves orphaned (the gate disposes them after each opening, so the series stays under the memory budget).</summary>
    Public Shared ReadOnly GateOrfanos As New List(Of PreviewControl)
#End If
    Private Sub EditorControl_Shown(sender As Object, e As EventArgs) Handles Me.Shown
#If DEBUG Then
        ' Ola 7g round 2 tester (WmMismaEscenaGate --ola7g, R2-7): the design before the round 2 - a second control replaces the field's, and the
        ' first one, never freed, is only quiesced (and it is not in Panel1 any more: nothing disposes it with the form).
        If WM_RenderExtensions.GateMutantOn("g7-shown-replacement") Then
            Dim previoSinUsar = EditPreviewControl
            EditPreviewControl = New PreviewControl With {.Dock = DockStyle.Fill}
            EditPreviewControl.Intent.DrawEngineSkippedForEditing = True
            Panel1.Controls.Remove(previoSinUsar)
            If previoSinUsar IsNot Nothing AndAlso Not previoSinUsar.IsDisposed Then previoSinUsar.BeginTeardown()
            GateOrfanos.Add(previoSinUsar)
            Panel1.Controls.Add(EditPreviewControl)
        End If
#End If
        If ComboBoxShapes.Items.Count > 0 Then ComboBoxShapes.SelectedIndex = 0
        Application.DoEvents()
        Process_render_Changes(True)
    End Sub

    ''' <summary>⛔ Fuerza que el cierre NO salga por <c>DialogResult.Abort</c>. <c>Open_Editor</c> usa Abort
    ''' como "no pasó nada, no recargues", y el camino del reweight fallido es un TERCER estado: no se
    ''' escribió nada A DISCO pero SÍ se descartó la shapedata en memoria. Sin esto, <c>selected.Reload(...)</c>
    ''' no corre, el preview principal no se limpia aunque esté mostrando este sliderset, y queda el DOM del
    ''' .osp con las ediciones del usuario contra un NIF/OSD vaciado.</summary>
    Private ForzarRecargaAlCerrar As Boolean = False

    Private Sub EditorControl_Closing(sender As Object, e As CancelEventArgs) Handles Me.Closing
        DialogResult = DialogResult.Continue
        If WroteFilesToDisk = True And SavedTargetProject = True Then DialogResult = DialogResult.OK
        If WroteFilesToDisk = True And SavedTargetProject = False Then DialogResult = DialogResult.Cancel
        If WroteFilesToDisk = False And SavedTargetProject = False Then DialogResult = DialogResult.Abort
        ' Ver ForzarRecargaAlCerrar: Continue cae en la rama de Reload de Open_Editor. Va DESPUES de los tres
        ' If de arriba, que son incondicionales y lo pisarian. `Continue` ya es el default de este handler.
        If ForzarRecargaAlCerrar Then DialogResult = DialogResult.Continue
        If EditPreviewControl IsNot Nothing AndAlso Not EditPreviewControl.IsDisposed Then
            EditPreviewControl.AllowMask = False
            EditPreviewControl.Enabled = False
        End If
        If Selected_Slider IsNot Nothing AndAlso Selected_Slider.Shapes IsNot Nothing Then
            For Each shap In Selected_Slider.Shapes
                shap.Wireframe = False
                shap.ShowTexture = True
                shap.ShowMask = False
                shap.ShowWeight = False
                shap.ApplyZaps = True
                shap.RenderHide = False
                shap.MaskedVertices.Clear()
            Next
        End If
        DisposeLastBitmap()
        ' The one release of the one preview control (ola 7g round 2, p7g-05): the lib's route, PreviewControl.Release (round 2b) -
        ' BeginTeardown, then Dispose: Clean and Control.Dispose, which frees its window and takes it out of Panel1.
        PreviewControl.Release(EditPreviewControl)
    End Sub
    Private Sub ButtonRenderScreenshot_Click(sender As Object, e As EventArgs) Handles ButtonRenderScreenshot.Click
        If IsNothing(EditPreviewControl) OrElse EditPreviewControl.IsDisposed Then Exit Sub

        Dim baseName As String = "render"
        If Not IsNothing(Selected_Slider) AndAlso String.IsNullOrWhiteSpace(Selected_Slider.Nombre) = False Then
            baseName = Selected_Slider.Nombre
        End If
        For Each ch In Path.GetInvalidFileNameChars()
            baseName = baseName.Replace(ch, "_"c)
        Next

        Using sd As New SaveFileDialog With {
            .AddExtension = True,
            .OverwritePrompt = True,
            .AddToRecent = False,
            .DefaultExt = "png",
            .Filter = "PNG image (*.png)|*.png",
            .FileName = baseName & "_" & Date.Now.ToString("yyyyMMdd_HHmmss") & ".png",
            .Title = "Save render screenshot"
        }
            If sd.ShowDialog() <> DialogResult.OK Then Exit Sub
            Dim fileName = sd.FileName
            ' F9 (r3 rev-15): the capture is requested - read from the next complete frame (after the programs being built, the card
            ' shows meanwhile) and saved in its callback; no wait on the UI thread. The button stays disabled until it arrives.
            ButtonRenderScreenshot.Enabled = False
            Dim r = EditPreviewControl.RequestCapture(
                Sub(bmp As Bitmap, why As String)
                    If Not ButtonRenderScreenshot.IsDisposed Then ButtonRenderScreenshot.Enabled = True
                    If why = "closed" Then Exit Sub
                    If IsNothing(bmp) Then
                        MsgBox(If(why Is Nothing, "Could not capture render preview", "Error saving render screenshot: " & why), vbOKOnly + vbCritical, "Error")
                        Exit Sub
                    End If
                    Try
                        bmp.Save(fileName, System.Drawing.Imaging.ImageFormat.Png)
                    Catch ex As Exception
                        MsgBox("Error saving render screenshot: " & ex.Message, vbOKOnly + vbCritical, "Error")
                    Finally
                        bmp.Dispose()
                    End Try
                End Sub)
            If r <> PreviewControl.CaptureRequestResult.Accepted Then
                ButtonRenderScreenshot.Enabled = True
                If r = PreviewControl.CaptureRequestResult.Busy Then MsgBox("A capture of the preview is already in progress", vbOKOnly + vbInformation, "Screenshot")
            End If
        End Using
    End Sub

    Private Sub ButtonMatCancel_Click(sender As Object, e As EventArgs) Handles ButtonMatCancel.Click
        If ComboBoxMaterials.SelectedIndex = -1 Then Exit Sub
        If Not WM_RenderExtensions.GateMutantOn("ed10-type-not-restored") Then Selected_Slider.NIFContent.ReponerTipo(_bloquesAnotados)
        Lee_Comboselected_Material(Path.Combine(MaterialPathTextbox.Text, ComboBoxMaterials.SelectedItem).Correct_Path_Separator)
    End Sub

    Private Sub ButtonMatSave_Click(sender As Object, e As EventArgs) Handles ButtonMatSave.Click
        Dim prefix = MaterialsPrefix
        Dim fil = FO4UnifiedMaterial_Class.CorrectMaterialPath(Selected_Shape.RelatedMaterial.path)
        If fil = "" OrElse FilesDictionary_class.Dictionary.ContainsKey(fil) = False Then
            ButtonMatSaveAs.PerformClick()
            Exit Sub
        End If
        Dim xx = FilesDictionary_class.Dictionary(fil)
        ' EMPAQUETADO: no se puede escribir dentro del BA2/BSA, pero el juego resuelve un archivo suelto en
        ' Data POR ENCIMA del mismo archivo empaquetado (es la misma precedencia que `Resolve_Conflict` le
        ' da a un suelto sobre una entrada de archive). Asi que se ofrece escribirlo suelto en la misma ruta
        ' relativa, avisando que va a tapar al del archive.
        Dim pregunta As String
        If xx.IsLosseFile Then
            pregunta = "Override material file?"
        Else
            pregunta = "This material is packed in '" & Path.GetFileName(xx.BA2File) & "'." & vbCrLf & vbCrLf &
                       "It will be saved as a loose file in Data, and in game the loose file overrides the one inside the BA2/BSA." & vbCrLf & vbCrLf &
                       "Continue?"
        End If
        ' "No" sale sin releer: releer aca volveria a cargar el material del disco y tiraria lo editado.
        If MsgBox(pregunta, vbYesNo + vbExclamation, "Warning") <> MsgBoxResult.Yes Then Exit Sub
        ' La ruta del suelto es la CLAVE (relativa a Data), no `xx.FullPath`: para una entrada empaquetada
        ' ese campo describe la ubicacion dentro del archive.
        Dim absPath = Path.Combine(Wardrobe_Manager_Form.Directorios.Fallout4data, fil)
        If Not Escribe_Material_Suelto(absPath) Then Exit Sub
        Registra_Y_Relee_Material_Suelto(fil, absPath)
    End Sub

    ''' <summary>Escribe el material de la shape seleccionada en <paramref name="absPath"/>. Devuelve False
    ''' (con el motivo ya mostrado) si no se pudo escribir; en ese caso el llamador NO sigue.</summary>
    Private Function Escribe_Material_Suelto(absPath As String) As Boolean
        Dim mat = Selected_Shape.RelatedMaterial.material
        ' Ola 7h round 4g (user decision): a material read partial or with the engine's defaults is saved AS IT WAS READ, and the user is
        ' told (its one producer, MaterialFileReader.AvisoAlGuardar). Taken before the save: the save does not change the read.
        Dim aviso = mat.AvisoAlGuardar(Selected_Shape.RelatedMaterial.path)
        ' ⛔ ESTE Try NO ES DECORACION. `Save_To_Bgsm` va por `EscrituraEnElLugar.GuardarConCopia`, que
        ' TIRA a proposito cuando no pudo dejar una copia verificada del archivo que va a pisar ("was
        ' NOT modified: its backup could not be created") — disco lleno, permisos, el archivo tomado.
        ' Sin este Try esa excepcion sale de un handler de WinForms y se lleva puesta la app, que es
        ' exactamente el defecto que `Mueve_Singles` ya tenia. Se muestra el motivo y NO se sigue:
        ' seguir refrescaria el combo como si el guardado hubiera salido bien.
        Try
            If TypeOf mat.Underlying_Material Is BGSM Then
                mat.Save_To_Bgsm(absPath)
            ElseIf TypeOf mat.Underlying_Material Is BGEM Then
                mat.Save_To_Bgem(absPath)
            End If
        Catch ex As Exception
            Logger.LogLazy(Function() $"[WM] Save material failed for '{absPath}': {ex}")
            MsgBox("Could not save the material file:" & vbCrLf & vbCrLf & ex.Message,
                   vbOKOnly + vbCritical, "Error")
            Return False
        End Try
        WroteFilesToDisk = True
        If aviso IsNot Nothing Then MsgBox(aviso, vbOKOnly + vbExclamation, "Warning")
        Return True
    End Function

    ''' <summary>Publica en el diccionario el suelto recien escrito y lo relee en el editor (combo, grilla,
    ''' etiqueta de origen y preview), para Save y Save as por igual.
    ''' <para>⛔ AddOrUpdate, NO TryAdd: si la clave ya existia (el mismo material en un BA2, o un suelto
    ''' que se acaba de pisar) TryAdd no hace nada y el diccionario sigue apuntando al archive, asi que la
    ''' relectura de abajo cargaba el material VIEJO del BA2 en vez del que se acaba de guardar.
    ''' AddOrUpdate ademas apila la entrada empaquetada debajo y purga el cache de bytes de la clave.</para></summary>
    Private Sub Registra_Y_Relee_Material_Suelto(key As String, absPath As String)
        Dim prefix = MaterialsPrefix
        MaterialesGuardados.Add(key)
        AnotarBloques()   ' lo editado quedo guardado: es lo que un Cancel posterior repone
        FilesDictionary_class.AddOrUpdateDictionaryEntry(key, New FilesDictionary_class.File_Location With {
            .BA2File = "",
            .Index = -1,
            .FullPath = key,
            .SourceOrder = Integer.MaxValue,
            .FileDate = IO.File.GetLastWriteTime(absPath)
        })
        Dim relativePath = key.StripPrefix(prefix)
        Selected_Shape.RelatedMaterial.path = relativePath
        MaterialPathTextbox.Text = prefix + Path.GetDirectoryName(relativePath)
        Dim fname = Path.GetFileName(relativePath)
        Dim existingIdx = ComboBoxMaterials.FindStringExact(fname)
        If existingIdx = -1 Then
            ComboBoxMaterials.SelectedIndex = ComboBoxMaterials.Items.Add(fname)
        Else
            ComboBoxMaterials.SelectedIndex = existingIdx
        End If
        Lee_Comboselected_Material(Path.Combine(MaterialPathTextbox.Text, ComboBoxMaterials.SelectedItem).Correct_Path_Separator)
        Iniciado_Edit()
    End Sub

    Private Sub ButtonMatSaveAs_Click(sender As Object, e As EventArgs) Handles ButtonMatSaveAs.Click
        Dim prefix = MaterialsPrefix
        Dim fil = FO4UnifiedMaterial_Class.CorrectMaterialPath(Selected_Shape.RelatedMaterial.path)
        If fil = "" Then fil = prefix
        If IO.Directory.Exists(Path.Combine(Wardrobe_Manager_Form.Directorios.Fallout4data, IO.Path.GetDirectoryName(fil))) = False Then
            IO.Directory.CreateDirectory(Path.Combine(Wardrobe_Manager_Form.Directorios.Fallout4data, IO.Path.GetDirectoryName(fil)))
        End If

        Dim ext = Path.GetExtension(fil)
        Dim filtro As String = " files (*" + ".bgsm" + ")|*.bgsm"
        If ext = "" AndAlso Selected_Shape.RelatedNifShader IsNot Nothing AndAlso Selected_Shape.RelatedNifShader.GetType Is GetType(BSEffectShaderProperty) Then filtro = " files (*" + ".bgem" + ")|*.bgem"
        If ext <> "" Then filtro = ext.Remove(0, 1).ToUpper + " files (*" + ext + ")|*" + ext
        ' Con material asignado el picker arranca con SU nombre (y en su carpeta); sin material,
        ' `fil` es solo el prefijo y GetFileName da "", o sea el nombre vacio de siempre.
        Using sd As New SaveFileDialog With {.AddExtension = True, .OverwritePrompt = True, .AddToRecent = False, .DefaultExt = ext, .Filter = filtro, .InitialDirectory = Path.Combine(Wardrobe_Manager_Form.Directorios.Fallout4data, Path.GetDirectoryName(fil)), .FileName = Path.GetFileName(fil), .Title = "Save material file"}
            If sd.ShowDialog = DialogResult.OK Then
                ' `sd.FileName` de un SaveFileDialog es SIEMPRE absoluto. Aca habia un
                ' `Path.Combine(Fallout4data, sd.FileName)` que no hacia nada —`Path.Combine` descarta el
                ' primer argumento cuando el segundo es absoluto—, y la linea decia algo que no pasaba. Lo
                ' confirma el `Path.GetRelativePath(Fallout4data, sd.FileName)` de mas abajo, que trata al
                ' mismo valor como absoluto.
                Dim absPath = sd.FileName
                If Not Escribe_Material_Suelto(absPath) Then Exit Sub
                Dim key = FO4UnifiedMaterial_Class.CorrectMaterialPath(Path.GetRelativePath(Wardrobe_Manager_Form.Directorios.Fallout4data, absPath)).Correct_Path_Separator
                Registra_Y_Relee_Material_Suelto(key, absPath)
            End If
            ' Cancelar NO relee: releer cargaria el material del disco y tiraria lo editado.
        End Using
    End Sub

    Private Sub ButtonMatLoad_Click(sender As Object, e As EventArgs) Handles ButtonMatLoad.Click
        Dim prefix = MaterialsPrefix
        Dim fil = FO4UnifiedMaterial_Class.CorrectMaterialPath(Selected_Shape.RelatedMaterial.path)
        If fil = "" Then fil = prefix

        Dim dict_used As FilesDictionary_class.DictionaryFilePickerConfig = FilesDictionary_class.MaterialsDictionary_BGSM_Filter
        If Selected_Shape.RelatedNifShader IsNot Nothing AndAlso Selected_Shape.RelatedNifShader.GetType Is GetType(BSEffectShaderProperty) Then
            dict_used = FilesDictionary_class.MaterialsDictionary_BGEM_Filter
        End If

        Dim filtered = FilesDictionary_class.GetFilteredKeys(dict_used)
        Dim initialKey As String = TryCast(fil, String)
        Using frm As New DictionaryFilePicker_Form(filtered, dict_used.RootPrefix, dict_used.AllowedExtensions, initialKey)
            If frm.ShowDialog() = DialogResult.OK Then
                Dim sel = frm.DictionaryPicker_Control1.SelectedKey
                If Not String.IsNullOrEmpty(sel) Then
                    Dim fullpath = FO4UnifiedMaterial_Class.CorrectMaterialPath(sel).StripPrefix(prefix)
                    Selected_Shape.RelatedMaterial.path = fullpath
                    Lee_Materials()
                    Iniciado_Edit()
                End If
            End If
        End Using
        If ComboBoxMaterials.SelectedItem IsNot Nothing AndAlso ComboBoxMaterials.SelectedItem.ToString() <> "" Then Lee_Comboselected_Material(Path.Combine(MaterialPathTextbox.Text, ComboBoxMaterials.SelectedItem).Correct_Path_Separator)
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles ButtonMaskByBones.Click
        Selected_Shape.MaskedVertices.UnionWith(Procesa_Bones_Mask)
        Process_render_Changes(False)
    End Sub
    Private Function Procesa_Bones_Mask() As HashSet(Of Integer)
        Dim bonesNames = Selected_Shape.RelatedBones.Select(Function(pf) pf.Name.String).ToList
        Dim lista As New HashSet(Of Integer)()

        ' Polymorphic bone-weight mask via ShapeSkinningData (flat 4-slot per-vertex).
        ' Hides the BSTriShape inline VertexData/SSE split AND works for NiTriShape family.
        ' Source of truth: adapter.GetSkinning() — reads BSVertexData inline for BS,
        ' NiSkinPartition/NiSkinData for NiTri (see NiTriShapeGeometry.FillFromPartition /
        ' FillFromSkinData).
        Dim maskSkinNullable = Selected_Shape.IR_Geometry?.GetSkinning()
        If Not maskSkinNullable.HasValue Then Return lista
        Dim maskSkin = maskSkinNullable.Value
        If maskSkin.BoneIndices Is Nothing OrElse maskSkin.BoneWeights Is Nothing Then Return lista
        Dim wpvM As Integer = If(maskSkin.WeightsPerVertex > 0, maskSkin.WeightsPerVertex, 4)

        For Each it As ListViewItem In ListView1.SelectedItems
            Dim min = CType(NumericUpDown1.Value, System.Half)
            Dim max = CType(NumericUpDown2.Value, System.Half)
            Dim bidx = bonesNames.IndexOf(it.Name)
            If bidx < 0 OrElse bidx > 255 Then Continue For  ' bone idx over byte range — out of palette

            Dim bidxByte As Byte = CByte(bidx And &HFF)
            For vi = 0 To maskSkin.VertexCount - 1
                Dim baseIdx = vi * wpvM
                For s = 0 To wpvM - 1
                    If maskSkin.BoneIndices(baseIdx + s) = bidxByte Then
                        Dim weight = maskSkin.BoneWeights(baseIdx + s)
                        If weight >= min AndAlso weight <= max Then
                            lista.Add(vi)
                        End If
                        Exit For   ' first matching slot wins (matches original Contains semantics)
                    End If
                Next
            Next
        Next
        Return lista
    End Function

    Private Sub Button4_Click_1(sender As Object, e As EventArgs) Handles ButtonMaskAll.Click
        Selected_Shape.MaskedVertices.UnionWith(Enumerable.Range(0, Selected_Shape.IR_Geometry.VertexCount))
        Process_render_Changes(False)
    End Sub

    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles ButtonUnmaskAll.Click
        Selected_Shape.MaskedVertices.Clear()
        Process_render_Changes(False)
    End Sub

    Private Sub Button6_Click(sender As Object, e As EventArgs) Handles ButtonInvertMask.Click
        Dim lista As New HashSet(Of Integer)
        lista.UnionWith(Selected_Shape.MaskedVertices)
        Selected_Shape.MaskedVertices.UnionWith(Enumerable.Range(0, Selected_Shape.IR_Geometry.VertexCount))

        Selected_Shape.MaskedVertices.ExceptWith(lista)
        Process_render_Changes(False)
    End Sub

    Private Sub Button3_Click_1(sender As Object, e As EventArgs) Handles ButtonUnmaskByBones.Click
        Selected_Shape.MaskedVertices.ExceptWith(Procesa_Bones_Mask)
        Process_render_Changes(False)
    End Sub
    Private SelectedZap As Slider_class = Nothing
    Private Sub Habilita_Zap_Buttons()
        If ListView2.SelectedItems.Count > 0 Then SelectedZap = ListView2.SelectedItems(0).Tag Else SelectedZap = Nothing
        Dim enab = Selected_Shape.ShowMask
        Dim zap = Not IsNothing(SelectedZap)
        ZapLoad.Enabled = zap And enab
        ZapExclude.Enabled = zap And enab
        ZapInclude.Enabled = zap And enab
        ZapCreate.Enabled = enab
        ZapInverted.Enabled = zap And enab
        Zap_Zap.Enabled = zap And enab
        Zap_Fix.Enabled = zap And enab
        GroupBoxZaps.Enabled = zap And enab AndAlso SelectedZap.IsManoloFix = True
        DeleteZap.Enabled = zap And enab
        ButtonClearZap.Enabled = zap And enab
        If Not IsNothing(SelectedZap) Then
            ZapInverted.Checked = SelectedZap.Invert
            Zap_Zap.Checked = SelectedZap.IsZap
            Zap_Fix.Checked = SelectedZap.IsManoloFix And Not SelectedZap.IsZap
        End If
    End Sub

    Private Sub ListView2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ListView2.SelectedIndexChanged
        Habilita_Zap_Buttons()
    End Sub

    Private Sub ZapCreate_Click(sender As Object, e As EventArgs) Handles ZapCreate.Click
        If Not ConfirmarDescarteDePreset() Then Exit Sub
        Dim nombre = InputBox("Zap name", "New Zap", "")
        If nombre = "" Then Exit Sub
        Dim otro = Selected_Slider.SliderConNombre(nombre)
        If otro IsNot Nothing Then
            MsgBox($"A slider named '{otro.Nombre}' already exists in the project. Choose another name.", vbCritical, "Error")
            Exit Sub
        End If
        Dim el = Selected_Slider.Nodo.OwnerDocument.CreateElement("Slider")
        el.SetAttribute("name", nombre)
        el.SetAttribute("zap", "true")
        el.SetAttribute("invert", "false")
        el.SetAttribute("default", "100")
        Dim slid As New Slider_class(el, Selected_Slider)
        Selected_Slider.Nodo.AppendChild(el)
        Selected_Slider.Sliders.Add(slid)
        Selected_Slider.NotifySlidersChanged()
        Selected_Slider.InvalidateAllLookupCaches()
        _LastSliderLayoutSignature = ""
        Actualiza_Preset()
        Lee_Zaps()
        Iniciado_Edit()
    End Sub

    Private Sub ZapLoad_Click(sender As Object, e As EventArgs) Handles ZapLoad.Click
        If ModifierKeys And Keys.Control Then
            Selected_Shape.MaskedVertices.ExceptWith(Get_Blocks_Verts)
        Else
            Selected_Shape.MaskedVertices.UnionWith(Get_Blocks_Verts)
        End If

        Process_render_Changes(False)
    End Sub

    Private Function Get_Blocks_Verts() As IEnumerable(Of Integer)
        Return SelectedZap.Datas.Where(Function(pf) pf.RelatedShape Is Selected_Shape).SelectMany(Function(pf) pf.RelatedOSDBlocks).SelectMany(Function(pf) pf.DataDiff).Select(Function(pq) CType(pq.Index, Integer))
    End Function


    Private Function EnsureEditableLocalZapData() As Slider_Data_class
        Dim dat = SelectedZap.Datas.FirstOrDefault(Function(pf) pf.RelatedShape Is Selected_Shape AndAlso pf.Islocal)
        If dat Is Nothing Then dat = SelectedZap.Datas.FirstOrDefault(Function(pf) pf.RelatedShape Is Selected_Shape)
        If dat Is Nothing Then
            Dim el = SelectedZap.Nodo.OwnerDocument.CreateElement("Data")
            el.SetAttribute("name", Selected_Shape.Target + SelectedZap.Nombre)
            el.SetAttribute("target", Selected_Shape.Target)
            el.SetAttribute("local", "true")
            el.InnerText = Selected_Slider.LocalOsdFileName + "\" + Selected_Shape.Target + SelectedZap.Nombre
            dat = New Slider_Data_class(el, SelectedZap)
            SelectedZap.Nodo.AppendChild(el)
            SelectedZap.Datas.Add(dat)
            Dim blockRoot = Selected_Slider.OSDContent_Local
            Dim block = New OSD_Block_Class(blockRoot) With {.BlockName = Selected_Shape.Target + SelectedZap.Nombre}
            blockRoot.Blocks.Add(block)
            Selected_Slider.InvalidateAllLookupCaches()
            Return dat
        End If

        If Not dat.Islocal Then
            For Each sourceBlock In dat.RelatedExternalOSDBlocks.ToList()
                If Not Selected_Slider.OSDContent_Local.Blocks.Any(
                    Function(b) b.BlockName.Equals(sourceBlock.BlockName, StringComparison.OrdinalIgnoreCase)) Then
                    Dim localBlock = New OSD_Block_Class(Selected_Slider.OSDContent_Local) With {.BlockName = sourceBlock.BlockName}
                    For Each src In sourceBlock.DataDiff
                        localBlock.DataDiff.Add(New OSD_DataDiff_Class With {.Index = src.Index, .X = src.X, .Y = src.Y, .Z = src.Z})
                    Next
                    localBlock.RebuildCompactArrays()
                    Selected_Slider.OSDContent_Local.Blocks.Add(localBlock)
                End If
            Next
            dat.Islocal = True
            dat.TargetOsd = Selected_Slider.LocalOsdFileName
            Selected_Slider.InvalidateAllLookupCaches()
        End If

        If Not dat.RelatedLocalOSDBlocks.Any() Then
            Dim blockRoot = Selected_Slider.OSDContent_Local
            Dim block = New OSD_Block_Class(blockRoot) With {.BlockName = dat.Nombre}
            blockRoot.Blocks.Add(block)
            Selected_Slider.InvalidateAllLookupCaches()
        End If

        Return dat
    End Function

    Private Function GetEditableLocalZapBlocks() As List(Of OSD_Block_Class)
        Return EnsureEditableLocalZapData().RelatedLocalOSDBlocks.ToList()
    End Function

    Private Function GetEditableSingleLocalZapBlock() As OSD_Block_Class
        Dim blocks = GetEditableLocalZapBlocks()
        If blocks.Count <> 1 Then Throw New Exception
        Return blocks(0)
    End Function

    ''' <summary>Zap, Conform, Merge and the layering tool ask here before they write slider data of <paramref name="shape"/> (ShapeRenameHelper.OfrecerRenombre). A
    ''' rename the user accepts stays, whatever the gesture does next: the list shows it and the project is marked as edited.</summary>
    ''' <returns>The gesture can go on.</returns>
    ''' <param name="creaSliders">The gesture creates the sliders it writes: it asks also in a project with none.</param>
    Private Function PuedeRecibirDatos(shape As Shape_class, Optional creaSliders As Boolean = False) As Boolean
        Dim r = ShapeRenameHelper.OfrecerRenombre(shape, Selected_Slider, creaSliders)
        If r.Renombrada Then
            ' Text only, as the Rename button (ComboBoxItemHelper): the shape can be another than the selected one (Merge's target).
            ComboBoxItemHelper.ReemplazarSinEvento(ComboBoxShapes, Selected_Slider.Shapes.IndexOf(shape), shape.Nombre, AddressOf ComboBoxShapes_SelectedIndexChanged)
            Iniciado_Edit()
        End If
        Return r.Sigue
    End Function

    Private Sub ZapInclude_Click(sender As Object, e As EventArgs) Handles ZapInclude.Click
        If Not PuedeRecibirDatos(Selected_Shape) Then Exit Sub
        Iniciado_Edit()
        Dim VertsToInclude As New HashSet(Of Integer)
        VertsToInclude.UnionWith(Selected_Shape.MaskedVertices)
        VertsToInclude.ExceptWith(Get_Blocks_Verts)
        Dim VertsToModify As New HashSet(Of Integer)
        VertsToModify.UnionWith(Selected_Shape.MaskedVertices)
        VertsToModify.ExceptWith(VertsToInclude)
        Dim block = GetEditableSingleLocalZapBlock()

        ' Inflate? — normals in NIF local space (pre-skinning), consistent with OSD delta space.
        ' Priority: (1) current viewport normals transformed back to local via M^T (covers morphs +
        ' RecalculateNormals); (2) NIF base normals; (3) vertex?center fallback.
        Dim rawNorms = Array.Empty(Of Vector3)
        If CheckBoxInflate.Checked Then
            Dim renderMesh = EditPreviewControl.Model.meshes.FirstOrDefault(Function(m) m.MeshData.Shape Is Selected_Shape)
            If renderMesh IsNot Nothing Then
                ' Normals are already in local space (GPU skinning) — use directly.
                Dim geom = renderMesh.MeshData.Meshgeometry
                ' geom.Normals ya es Vector3 (Single): sin conversion.
                rawNorms = Enumerable.Range(0, geom.Normals.Length) _
                    .Select(Function(i) SafeNormalize(geom.Normals(i))).ToArray()
            Else
                ' Polymorphic via IR_Geometry (adapter).  HasNormals / GetNormals /
                ' GetVertexPositions / Bounds are all on IShapeGeometry.  Bounds comes from
                ' BSTriShape.Bounds (struct) or NiTriShapeData.Bounds via the adapter.
                Dim tri = Selected_Shape.IR_Geometry
                If tri.HasNormals Then
                    rawNorms = tri.GetNormals().Select(Function(n) SafeNormalize(New Vector3(n.X, n.Y, n.Z))).ToArray()
                Else
                    Dim sphereCenter = New Vector3(tri.Bounds.Center.X,
                                                   tri.Bounds.Center.Y,
                                                   tri.Bounds.Center.Z)
                    rawNorms = tri.GetVertexPositions().Select(Function(v) SafeNormalize(New Vector3(v.X, v.Y, v.Z) - sphereCenter)).ToArray()
                End If
            End If
        End If

        ' Nuevos
        Dim Norm As Vector3
        Dim Diff As Vector3
        If SelectedZap.IsZap Then
            Diff = New Vector3(0, 1, 0)
        Else
            Diff = New Vector3(Fix_X.Value / 10, Fix_Y.Value / 10, Fix_Z.Value / 10)
        End If
        Dim vector = Diff
        For Each ver In VertsToInclude
            vector = Diff
            If SelectedZap.IsZap Then
                block.DataDiff.Add(New OSD_DataDiff_Class With {.Index = ver, .X = Diff.X, .Y = Diff.Y, .Z = Diff.Z})
            Else
                If CheckBoxInflate.Checked Then
                    Norm = rawNorms(ver)
                    vector = BuildInflateDeltaLocal(Norm, Diff)
                End If
                block.DataDiff.Add(New OSD_DataDiff_Class With {.Index = ver, .X = vector.X, .Y = vector.Y, .Z = vector.Z})
            End If
        Next

        ' Existentes
        For Each dd In block.DataDiff.ToList
            vector = Diff
            If VertsToModify.Contains(dd.Index) Then
                If SelectedZap.IsZap Then
                    dd.X = Diff.X
                    dd.Y = Diff.Y
                    dd.Z = Diff.Z
                Else
                    If IncrementalCheck.Checked Then
                        Dim old As New Vector3(dd.X, dd.Y, dd.Z)
                        If CheckBoxInflate.Checked Then
                            Norm = rawNorms(dd.Index)
                            vector = old + BuildInflateDeltaLocal(Norm, Diff)
                        Else
                            vector += old
                        End If
                    Else
                        If CheckBoxInflate.Checked Then
                            Norm = rawNorms(dd.Index)
                            vector = BuildInflateDeltaLocal(Norm, Diff)
                        End If
                    End If
                    dd.X = vector.X
                    dd.Y = vector.Y
                    dd.Z = vector.Z
                End If
            End If
        Next
        block.RebuildCompactArrays()
        ' C-3: Invalidate cached morph diffs after DataDiff mutation
        Selected_Shape.MorphDiffs = Nothing
        Process_render_Changes(False)
    End Sub

    Private Sub ZapExclude_Click(sender As Object, e As EventArgs) Handles ZapExclude.Click
        If Not PuedeRecibirDatos(Selected_Shape) Then Exit Sub
        Iniciado_Edit()
        Dim VertsToExclude As New HashSet(Of Integer)
        VertsToExclude.UnionWith(Selected_Shape.MaskedVertices)
        VertsToExclude.IntersectWith(Get_Blocks_Verts)
        For Each bl In GetEditableLocalZapBlocks()
            For Each dd In bl.DataDiff.ToList
                If VertsToExclude.Contains(dd.Index) Then
                    bl.DataDiff.Remove(dd)
                End If
            Next
            bl.RebuildCompactArrays()
        Next
        ' C-3: Invalidate cached morph diffs after DataDiff mutation
        Selected_Shape.MorphDiffs = Nothing
        Process_render_Changes(False)
    End Sub

    Private Sub ZapInverted_CheckedChanged(sender As Object, e As EventArgs) Handles ZapInverted.CheckedChanged
        If IsNothing(SelectedZap) Then Exit Sub
        If SelectedZap.Invert <> ZapInverted.Checked Then Iniciado_Edit()
        SelectedZap.Invert = ZapInverted.Checked
        Process_render_Changes(False)
    End Sub
    Private Sub Cambia_Tipo_Zap()
        If IsNothing(SelectedZap) OrElse ListView2.SelectedItems.Count = 0 Then Exit Sub
        Dim tipo As String = "Zap"
        If SelectedZap.IsZap = True Then
            GroupBoxZaps.Enabled = False
        Else
            GroupBoxZaps.Enabled = True
            tipo = "Fix"
        End If
        ListView2.SelectedItems(0).SubItems(1).Text = tipo
        Process_render_Changes(False)
    End Sub
    Private Sub Zap_Fix_CheckedChanged(sender As Object, e As EventArgs) Handles Zap_Fix.CheckedChanged
        If IsNothing(SelectedZap) Then Exit Sub
        If SelectedZap.IsManoloFix <> Zap_Fix.Checked Then Iniciado_Edit()
        SelectedZap.IsManoloFix = Zap_Fix.Checked
        SelectedZap.IsZap = Not Zap_Fix.Checked
        Cambia_Tipo_Zap()
    End Sub

    Private Sub Zap_Zap_CheckedChanged(sender As Object, e As EventArgs) Handles Zap_Zap.CheckedChanged
        If IsNothing(SelectedZap) Then Exit Sub
        If SelectedZap.IsManoloFix <> Not Zap_Zap.Checked Then Iniciado_Edit()
        SelectedZap.IsManoloFix = Not Zap_Zap.Checked
        SelectedZap.IsZap = Zap_Zap.Checked
        Cambia_Tipo_Zap()
    End Sub

    Private Sub DeleteZap_Click(sender As Object, e As EventArgs) Handles DeleteZap.Click
        If Not ConfirmarDescarteDePreset() Then Exit Sub
        If MsgBox("Are you sure you want to delete this slider?", vbYesNo, "Warning") = MsgBoxResult.Yes Then
            Iniciado_Edit()

            Selected_Slider.QuitarSlider(SelectedZap)
            SelectedZap = Nothing
            _LastSliderLayoutSignature = ""
            Actualiza_Preset()

            Lee_Zaps()
        End If
        Habilita_Zap_Buttons()
        Process_render_Changes(False)
    End Sub
    Private Function Get_Zap_Verts() As IEnumerable(Of Integer)
        Return SelectedZap.Datas.SelectMany(Function(pf) pf.RelatedOSDBlocks).SelectMany(Function(pf) pf.DataDiff).Select(Function(pq) CType(pq.Index, Integer))
    End Function
    Private Sub ButtonClearZap_Click(sender As Object, e As EventArgs) Handles ButtonClearZap.Click
        If Not PuedeRecibirDatos(Selected_Shape) Then Exit Sub
        Iniciado_Edit()
        Dim VertsToExclude As New HashSet(Of Integer)
        VertsToExclude.UnionWith(Get_Zap_Verts)
        For Each bl In GetEditableLocalZapBlocks()
            For Each dd In bl.DataDiff.ToList
                If VertsToExclude.Contains(dd.Index) Then
                    bl.DataDiff.Remove(dd)
                End If
            Next
            bl.RebuildCompactArrays()
        Next
        ' C-3: Invalidate cached morph diffs after DataDiff mutation
        Selected_Shape.MorphDiffs = Nothing
        Process_render_Changes(False)
    End Sub

    Private Sub ButtonCopyPath_Click(sender As Object, e As EventArgs) Handles ButtonCopyPath.Click
        If ComboBoxMaterials.SelectedIndex = -1 Then Exit Sub
        Dim path = (MaterialPathTextbox.Text + "\" + ComboBoxMaterials.SelectedItem.ToString).Correct_Path_Separator
        Dim relativePath = path.StripPrefix(MaterialsPrefix)
        If relativePath.Equals("Embedded", StringComparison.OrdinalIgnoreCase) Then
            path = relativePath
        Else
            path = FO4UnifiedMaterial_Class.CorrectMaterialPath(path).StripPrefix(MaterialsPrefix)
        End If
        Clipboard.SetText(path)
    End Sub

    Private Sub ComboBoxPresets_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxPresets.SelectedIndexChanged
        Actualiza_Preset()
        ' ⛔ PINTAR LA LISTA ANTES DEL RENDER. Los dos corren seguidos en este mismo handler, o sea en
        ' el hilo de UI, y Windows no repinta hasta que el handler VUELVE: los sliders ya tenían su
        ' valor nuevo en memoria pero se seguían viendo los viejos hasta que terminaba el pase de
        ' morphs + TBN de TODAS las shapes (en un proyecto de 60 como Dracania eso es lo que se siente
        ' como que "no aparecen"). Este Update() no acelera el render — hace que la lista deje de
        ' esperarlo.
        TableLayoutPanel4.Update()
        Process_render_Changes(False)
    End Sub

    Private Sub RadioButton2_CheckedChanged(sender As Object, e As EventArgs) Handles RadioButton2.CheckedChanged
        EditPreviewControl.InvertMasking = RadioButton2.Checked
    End Sub

    Private Sub RadioButton1_CheckedChanged(sender As Object, e As EventArgs) Handles RadioButton1.CheckedChanged
        EditPreviewControl.InvertMasking = Not RadioButton1.Checked
    End Sub

    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles ButtonCancelPreset.Click
        Actualiza_Preset()
        Process_render_Changes(False)
    End Sub

    Private Sub Buttonsave_Click(sender As Object, e As EventArgs) Handles ButtonSavePreset.Click
        ' Ola 7g (p7e-10): sin preset elegido no hay archivo que guardar (el mismo guard que Borrar, Button10_Click).
        If ComboBoxPresets.SelectedItem Is Nothing Then Exit Sub
        Dim nombre = ComboBoxPresets.SelectedItem.ToString()
        Dim entrada As SlidersPreset_Class = Nothing
        If nombre = "" OrElse Not WM_SliderPresets.Presets.TryGetValue(nombre, entrada) OrElse entrada Is Nothing Then Exit Sub
        SavePresetXml(entrada.Filename, nombre, False)
    End Sub
    Public Function SavePresetXml(path As String, Nombre As String, delete As Boolean) As Boolean
        Try
            If delete = False Then
                If WM_SliderPresets.Presets.ContainsKey(Nombre) Then
                    If WM_SliderPresets.Presets(Nombre).Filename.Equals(path, StringComparison.OrdinalIgnoreCase) Then
                        If MsgBox("Preset " + Nombre + " already exist. Do you want to ovewrite?", vbYesNo, "Warning") = MsgBoxResult.No Then Return False
                    Else
                        MsgBox("Preset " + Nombre + " already exist in another file ", vbCritical, "Warning")
                        Return False
                    End If
                End If
            Else
                If MsgBox("Are you sure you want to delete Preset " + Nombre + "?", vbYesNo, "Warning") = MsgBoxResult.No Then Return False
            End If
            If IO.Directory.Exists(IO.Path.GetDirectoryName(path)) = False Then
                IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(path))
            End If
            ' ⚠️ SEED-IF-MISSING, FUERA DEL ALCANCE DE LA LEY DE `EscrituraEnElLugar`, y se dice acá para
            ' que el próximo censo de CREATE_ALWAYS no lo levante como falso positivo: el `If Exists =
            ' False` de arriba garantiza que este `CreateText` NUNCA pisa nada — crea el esqueleto vacío
            ' y listo. No hay dato del usuario que perder y no hay atributo OCULTO que esquivar (un
            ' archivo que no existe no tiene atributos). Quien SÍ pisa el preset del usuario es el
            ' `doc.Save` de más abajo, y ése ya va por la ley.
            If IO.File.Exists(path) = False Then
                Using writer = IO.File.CreateText(path)
                    writer.WriteLine("<?xml version=" + Chr(34) + "1.0" + Chr(34) + " encoding=" + Chr(34) + "UTF-8" + Chr(34) + "?>")
                    writer.WriteLine("<SliderPresets>")
                    writer.WriteLine("</SliderPresets>")
                    writer.Flush()
                End Using
            End If

            Dim doc = XDocument.Load(path)
            Dim sel = doc.Root.Elements("Preset").Where(Function(pf) pf.Attribute("name").Value.Equals(Nombre, StringComparison.OrdinalIgnoreCase)).FirstOrDefault
            If IsNothing(sel) Then
                Dim setName As String = If(String.IsNullOrWhiteSpace(Selected_Preset?.SetName), "CBBE Body", Selected_Preset.SetName)
                sel = New XElement("Preset", New XAttribute("name", Nombre), New XAttribute("set", setName))
                doc.Root.Add(sel)
            End If


            ' Se declara afuera: lo que se ESCRIBIO es tambien lo que tiene que quedar en memoria.
            Dim campos As Dictionary(Of String, SliderSet_Class.ParDePreset) = Nothing
            If delete Then
                sel.Remove()
            Else
                If CheckBoxIncGroups.Checked = False Then
                    For Each gr As XElement In sel.Elements("Group").ToList
                        gr.Remove()
                    Next
                End If

                For Each gr As XElement In sel.Elements("SetSlider").ToList
                    gr.Remove()
                Next
                ' ⛔ Se emite EXACTAMENTE el par big/small por slider, que es el modelo del archivo:
                ' `SavePreset` del canónico recorre los DOS campos del slider y emite un
                ' <SetSlider size="big"> y otro size="small" — nunca `both`, nunca `default`, y jamás
                ' dos entradas con el mismo (name,size). BodySlide sólo RECONOCE small/big/both
                ' (SliderPresets.cpp): con cualquier otro token los dos campos le quedan en el
                ' centinela -10000 y la entrada le queda INERTE. Por eso ya no se emite `default`, que
                ' es lo que WM escribía: medido sobre el preset `Manolo`, sus 85 entradas así movían
                ' 14.168 de 22.708 vértices según con qué herramienta construyeras.
                ' ⚠️ El LECTOR sigue aceptando `default` — hay 999 entradas así en los presets del
                ' disco, todas en archivos que escribió WM, y tienen que seguir construyendo igual.
                '
                ' Por eso hay que RESOLVER antes de escribir, y no emitir una entrada por cada
                ' `Selected_Preset.Sliders`: esa lista trae hasta TRES tallas por nombre (Default, Big,
                ' Small, las carga Actualiza_Preset), así que escribir una por elemento dejaba cuatro
                ' <SetSlider> por slider — big(Default), small(Default), big(Big), small(Small) — de los
                ' cuales los dos primeros quedan pisados. El valor final salía bien de casualidad,
                ' porque el lector es last-wins; cualquier consumidor first-wins leía el valor de
                ' Default, y el archivo tenía duplicados que el escritor canónico no puede producir.
                '
                ' La resolución usa el MISMO modelo que el lector (dos campos por slider, cada entrada
                ' pisa el suyo, gana la última), así que el resultado efectivo no cambia.
                '
                ' La ley vive en SliderSet_Class.PliegaPresetParaGuardar, no acá: sacarla del Form es
                ' lo que la hace testeable — el editor no tiene cobertura automática y esto era
                ' justamente una regla de bytes.
                Dim excluidos As New HashSet(Of String)(StringComparer.Ordinal)
                For Each sli In Selected_Preset.Sliders
                    If sli.Category = nif_cat AndAlso CheckBoxIncNIF.Checked = False Then excluidos.Add(sli.Name)
                    If sli.Category = Slid_cat AndAlso CheckBoxIncSlid.Checked = False Then excluidos.Add(sli.Name)
                Next
                Dim previo As SlidersPreset_Class = Nothing
                WM_SliderPresets.Presets.TryGetValue(Nombre, previo)
                campos = If(Selected_Slider Is Nothing,
                                New Dictionary(Of String, SliderSet_Class.ParDePreset)(StringComparer.OrdinalIgnoreCase),
                                Selected_Slider.PliegaPresetParaGuardar(previo, Selected_Preset,
                                                                        Function(n) excluidos.Contains(n)))
                Dim vBig As New Dictionary(Of String, String)(StringComparer.Ordinal)
                Dim vSmall As New Dictionary(Of String, String)(StringComparer.Ordinal)
                For Each kv In campos
                    If Not Single.IsNaN(kv.Value.Big) Then vBig(kv.Key) = kv.Value.Big.ToString(CultureInfo.InvariantCulture)
                    If Not Single.IsNaN(kv.Value.Small) Then vSmall(kv.Key) = kv.Value.Small.ToString(CultureInfo.InvariantCulture)
                Next
                ' Ordinal por nombre: el canónico las recorre desde un `std::map<std::string, …>`.
                For Each nom In vBig.Keys.Concat(vSmall.Keys).Distinct().OrderBy(Function(n) n, StringComparer.Ordinal)
                    Dim vb As String = Nothing, vs As String = Nothing
                    If vBig.TryGetValue(nom, vb) Then
                        sel.Add(New XElement("SetSlider", New XAttribute("name", nom),
                                             New XAttribute("size", "big"), New XAttribute("value", vb)))
                    End If
                    If vSmall.TryGetValue(nom, vs) Then
                        sel.Add(New XElement("SetSlider", New XAttribute("name", nom),
                                             New XAttribute("size", "small"), New XAttribute("value", vs)))
                    End If
                Next
            End If

            Dim contar = doc.Root.Elements("Preset").Count
            ' ⛔ NO `doc.Save(path)`: abre el destino con CREATE_ALWAYS por adentro, que sobre un archivo
            ' OCULTO da ACCESS_DENIED y bajo Mod Organizer / Vortex saca el archivo de su mod. Y va CON
            ' COPIA: el archivo de presets es DATO DEL USUARIO —puede tener decenas de presets suyos,
            ' de los cuales este guardado toca UNO— y no se regenera desde ningún lado.
            ' Ver Ba2_Bsa_Library\EscrituraEnElLugar.vb.
            GuardarXDocumentConCopia(path, doc)
            WroteFilesToDisk = True


            If delete Then
                WM_SliderPresets.Presets.Remove(Nombre)
                ComboBoxPresets.QuitarItem(Nombre)
            Else
                ' ⛔ La copia en memoria se arma con lo que se ESCRIBIO, no con Selected_Preset.
                ' Selected_Preset es la lista de TRABAJO del editor: el catalogo entero x 3 tallas mas
                ' los sliders del proyecto x 3. Clonando eso, el proximo guardado tomaba esa lista como
                ' "lo que ya habia en el archivo" y volvia a fijar todo — el mismo bug que arregla
                ' PliegaPresetParaGuardar, entrando por la puerta de atras al segundo Save.
                Dim cloned As New SlidersPreset_Class With {
                    .Name = Nombre, .Filename = path,
                    .SetName = Selected_Preset.SetName,
                    .GroupNames = Selected_Preset.GroupNames.ToList}
                If campos IsNot Nothing Then
                    For Each nom In campos.Keys.OrderBy(Function(n) n, StringComparer.Ordinal)
                        Dim par = campos(nom)
                        If Not Single.IsNaN(par.Big) Then cloned.Sliders.Add(
                            New PresetSlider_Class With {.Name = nom, .Size = WM_Config.SliderSize.Big, .Value = par.Big})
                        If Not Single.IsNaN(par.Small) Then cloned.Sliders.Add(
                            New PresetSlider_Class With {.Name = nom, .Size = WM_Config.SliderSize.Small, .Value = par.Small})
                    Next
                End If
                If WM_SliderPresets.Presets.TryAdd(Nombre, cloned) = False Then
                    WM_SliderPresets.Presets(Nombre) = cloned
                Else
                    ComboBoxPresets.Items.Add(Nombre)
                End If
                ' ⛔ `FindString` busca por PREFIJO: devuelve el primer ítem que EMPIEZA con el texto, así
                ' que guardar "Body" seleccionaba "BodySlim" si venía antes — y como el cambio de selección
                ' dispara la carga, los valores de ESE preset se cargaban encima. Y `FindStringExact` no
                ' distingue mayúsculas, el diccionario de presets sí (ordinal): "body" elegía "Body". La regla
                ' única de los combos de presets y poses (ola 7g): el nombre exacto, Ordinal (WM_ComboSeleccion).
                ComboBoxPresets.SeleccionarExactoOPrimero(Nombre)
#If DEBUG Then
                ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 18): HEAD's FindStringExact (exact, any case).
                If WM_RenderExtensions.GateMutantOn("g7-saveas-findstringexact") Then ComboBoxPresets.SelectedIndex = ComboBoxPresets.FindStringExact(Nombre)
#End If
            End If

            If delete AndAlso contar = 0 Then
                IO.File.Delete(path)
            End If
            Return True
        Catch ex As Exception
            MsgBox("Error writing Preset " + Nombre + " in file " + path, vbCritical, "Error")
            Return False
        End Try

    End Function
    Public Function SavePoseXML(path As String, Nombre As String, delete As Boolean, tipo As Poses_class.Pose_Source_Enum) As Boolean
        Try
            Dim Keyname = Poses_class.KeyName(Nombre, tipo)
            Dim KeynameBS = Poses_class.KeyName(Nombre, Poses_class.Pose_Source_Enum.BodySlide)
            Dim KeynameActual As String = Poses_class.KeyName(Nombre, tipo)

            If delete = False Then
                If WM_SliderPresets.Poses.ContainsKey(Keyname) OrElse WM_SliderPresets.Poses.ContainsKey(KeynameBS) Then
                    Dim foundKey = If(WM_SliderPresets.Poses.ContainsKey(Keyname), Keyname, KeynameBS)
                    If WM_SliderPresets.Poses(foundKey).Filename.Equals(path, StringComparison.OrdinalIgnoreCase) Then
                        If MsgBox("Pose " + Nombre + " already exist. Do you want to ovewrite?", vbYesNo, "Warning") = MsgBoxResult.No Then Return False
                    Else
                        MsgBox("Pose " + Nombre + " already exist in another file ", vbCritical, "Warning")
                        Return False
                    End If
                End If
            Else
                If MsgBox("Are you sure you want to delete pose " + Nombre + "?", vbYesNo, "Warning") = MsgBoxResult.No Then Return False
            End If
            WroteFilesToDisk = True

            If delete AndAlso tipo = Poses_class.Pose_Source_Enum.ScreenArcher Then
                If IO.File.Exists(path) Then
                    IO.File.Delete(path)
                End If
            End If
            Dim contar As Integer = 1
            If Not delete OrElse tipo <> Poses_class.Pose_Source_Enum.ScreenArcher Then
                If IO.Directory.Exists(IO.Path.GetDirectoryName(path)) = False Then
                    IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(path))
                End If

                ' ⚠️ SEED-IF-MISSING, fuera del alcance de la ley: el `If Exists = False` garantiza que
                ' esto no pisa nada. Quien pisa la pose del usuario es el `doc.Save` de abajo, y ése ya
                ' va por la ley. Mismo caso que el esqueleto de SliderPresets, más arriba.
                If IO.File.Exists(path) = False Then
                    Using writer = IO.File.CreateText(path)
                        writer.WriteLine("<?xml version=" + Chr(34) + "1.0" + Chr(34) + " encoding=" + Chr(34) + "UTF-8" + Chr(34) + "?>")
                        writer.WriteLine("<PoseData>")
                        writer.WriteLine("</PoseData>")
                        writer.Flush()
                    End Using
                End If

                Dim doc = XDocument.Load(path)
                Dim sel = doc.Root.Elements("Pose").Where(Function(pf) pf.Attribute("name").Value.Equals(Nombre, StringComparison.OrdinalIgnoreCase)).FirstOrDefault
                If IsNothing(sel) Then
                    sel = New XElement("Pose", New XAttribute("name", Nombre), New XAttribute("WMPose", "true"))
                    doc.Root.Add(sel)
                Else
                    If IsNothing(sel.Attribute("WMPose")) Then
                        sel.Add(New XAttribute("WMPose", "true"))
                    Else
                        sel.Attribute("WMPose").Value = "true"
                    End If
                End If

                If delete Then
                    sel.Remove()
                Else

                    For Each gr As XElement In sel.Elements("Bone").ToList
                        gr.Remove()
                    Next

                    For Each tr In Selected_Pose.Transforms.Where(Function(pf) pf.Value.Isidentity = False)
                        Dim nuevo As New XElement("Bone",
                                                  New XAttribute("name", tr.Key),
                                                  New XAttribute("rotX", tr.Value.Yaw.ToString(CultureInfo.InvariantCulture)),
                                                  New XAttribute("rotY", tr.Value.Pitch.ToString(CultureInfo.InvariantCulture)),
                                                  New XAttribute("rotZ", tr.Value.Roll.ToString(CultureInfo.InvariantCulture)),
                                                  New XAttribute("transX", tr.Value.X.ToString(CultureInfo.InvariantCulture)),
                                                  New XAttribute("transY", tr.Value.Y.ToString(CultureInfo.InvariantCulture)),
                                                  New XAttribute("transZ", tr.Value.Z.ToString(CultureInfo.InvariantCulture)),
                                                  New XAttribute("scale", tr.Value.Scale.ToString(CultureInfo.InvariantCulture)), tr.Value.AtributosPerEje()
                                                   )
                        sel.Add(nuevo)
                    Next
                End If
                contar = doc.Root.Elements("Pose").Count



                ' Con copia y en el lugar: la pose es dato del usuario. Ver el guardado de presets.
                GuardarXDocumentConCopia(path, doc)
            End If
            Dim SafExported As Boolean = False
            If Not delete AndAlso CheckBoxSaveSAF.Checked Then SafExported = ExportSaf(Nombre)

            If delete Or KeynameActual <> Keyname Then
                WM_SliderPresets.Poses.Remove(KeynameActual)
                If delete Then
                    ComboBoxPoses.QuitarItem(KeynameActual)
                Else
                    ComboBoxPoses.Items.Remove(KeynameActual)
                End If
            End If

            If Not delete Then
                Dim cloned As Poses_class = Selected_Pose.Clone
                cloned.Filename = path
                cloned.Name = Nombre
                If WM_SliderPresets.Poses.TryAdd(Keyname, cloned) = False Then
                    WM_SliderPresets.Poses(Keyname) = cloned
                Else
                    ComboBoxPoses.Items.Add(Keyname)
                End If

                ComboBoxPoses.SeleccionarExactoOPrimero(Keyname)
#If DEBUG Then
                ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 21): HEAD's FindString (a prefix, any case).
                If WM_RenderExtensions.GateMutantOn("g7-pose-findstring") Then ComboBoxPoses.SelectedIndex = ComboBoxPoses.FindString(Keyname)
#End If
            End If
            If delete AndAlso contar = 0 Then
                IO.File.Delete(path)
            End If
            Return True
        Catch ex As Exception
            If Not delete Then
                MsgBox("Error writing pose " + Nombre + " in file " + path, vbCritical, "Error")
            Else
                MsgBox("Error deleting pose " + Nombre + " in file " + path, vbCritical, "Error")
            End If
            Return False
        End Try

    End Function

    Private Function ExportSaf(Nombre As String) As Boolean
        ' Build+write the SAM (ScreenArcher) JSON via the shared helper (WM_RenderExtensions).
        ' Reads the currently-posed SkeletonInstance.Default — same as before.
        Dim Export As Poses_class = ExportSamPoseFile(Nombre)
        If Export Is Nothing Then Return False

        Dim Keyname = Poses_class.KeyName(Nombre, Poses_class.Pose_Source_Enum.ScreenArcher)
        If WM_SliderPresets.Poses.TryAdd(Keyname, Export) = False Then
            WM_SliderPresets.Poses(Keyname) = Export
        Else
            ComboBoxPoses.Items.Add(Keyname)
        End If
        Return True
    End Function

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles ButtonSaveAsPreset.Click
        Dim nombre = InputBox("Preset Name", "Preset", "")
        Dim filename = Path.Combine(Wardrobe_Manager_Form.Directorios.SliderPresetsRoot, "ManoloPresets.xml")
        If nombre <> "" Then
            SavePresetXml(filename, nombre, False)
        End If
    End Sub

    Private Sub Button10_Click(sender As Object, e As EventArgs) Handles ButtondelPreset.Click
        ' ⛔ EL GUARD QUE HABÍA ESTABA MUERTO: el `If nombre <> ""` venía DESPUÉS de usar `nombre` como
        ' clave del diccionario, así que no podía salvar de nada. Y `SelectedItem` no se comprobaba,
        ' que era el NullReferenceException que cerraba la aplicación.
        If ComboBoxPresets.SelectedItem Is Nothing Then Exit Sub
        Dim nombre = ComboBoxPresets.SelectedItem.ToString()
        If nombre = "" Then Exit Sub
        Dim entrada As SlidersPreset_Class = Nothing
        If Not WM_SliderPresets.Presets.TryGetValue(nombre, entrada) OrElse entrada Is Nothing Then Exit Sub
        SavePresetXml(entrada.Filename, nombre, True)
    End Sub

    Private Sub CheckBoxShowVColors_CheckedChanged(sender As Object, e As EventArgs) Handles RenderCheckVertexColors.CheckedChanged
        If IsNothing(Selected_Shape) Then Exit Sub
        Selected_Shape.ShowVertexColor = RenderCheckVertexColors.Checked
        RequestPreviewRedraw()
    End Sub

    Private Sub SingleBoneCheck_CheckedChanged(sender As Object, e As EventArgs) Handles SingleBoneCheck.CheckedChanged
        EditPreviewControl.Model.SingleBoneSkinning = SingleBoneCheck.Checked
        ComboBoxPoses.Enabled = Not SingleBoneCheck.Checked
        UPdate_Pose_Buttons()                                                        ' the bake buttons depend on the box
        EditPreviewControl.ForceRerender(RenderDirtyFlags.Shapes Or RenderDirtyFlags.Camera)
    End Sub

    Private Sub ButtonMakeGradient_Click(sender As Object, e As EventArgs) Handles ButtonMakeGradient.Click
        If IsNothing(Selected_Material) Then Exit Sub
        Selected_Material.GrayscaleToPaletteColor = True
        Selected_Material.GreyscaleTexture = "ManoloCloned\ManoloShared\gradient_inverse.dds"
        Selected_Material.GrayscaleToPaletteScale = 0.5
        Update_Grayscale()
        Iniciado_Edit()
        EditPreviewControl.ForceRerender(RenderDirtyFlags.Textures)
    End Sub

    Private Sub ColorComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ColorComboBox1.SelectedIndexChanged
        If IsNothing(Selected_Shape) Then Exit Sub
        Selected_Shape.Wirecolor = ColorComboBox1.SelectedColor
        RequestPreviewRedraw()
    End Sub

    Private Sub Button8_Click_1(sender As Object, e As EventArgs) Handles ButtonGrowMask.Click
        AddNeighborVerticesOnce(Selected_Shape.MaskedVertices, Selected_Shape.IR_Geometry.GetTriangles())
        Process_render_Changes(False)
    End Sub

    Private Shared Sub AddNeighborVerticesOnce(marked As HashSet(Of Integer), triangles As List(Of NiflySharp.Structs.Triangle))
        If marked.Count = 0 Then Exit Sub
        Dim original = New HashSet(Of Integer)
        original.UnionWith(marked)
        For Each tri As NiflySharp.Structs.Triangle In triangles
            ' si alguno de los tres ya está marcado...
            If original.Contains(tri(0)) OrElse original.Contains(tri(1)) OrElse original.Contains(tri(2)) Then
                ' ...añadimos los tres al HashSet
                marked.Add(tri(0))
                marked.Add(tri(1))
                marked.Add(tri(2))
            End If
        Next

    End Sub
    Private Shared Sub RemoveNeighborVerticesOnce(marked As HashSet(Of Integer), triangles As List(Of NiflySharp.Structs.Triangle), vertexCount As Integer)
        If marked.Count = vertexCount Then Exit Sub
        Dim original = New HashSet(Of Integer)
        original.UnionWith(marked)
        For Each tri As NiflySharp.Structs.Triangle In triangles
            ' si alguno de los tres ya está marcado...
            If Not original.Contains(tri(0)) OrElse Not original.Contains(tri(1)) OrElse Not original.Contains(tri(2)) Then
                ' ...añadimos los tres al HashSet
                marked.Remove(tri(0))
                marked.Remove(tri(1))
                marked.Remove(tri(2))
            End If
        Next

    End Sub

    Private Sub NumericMaskRadius_ValueChanged(sender As Object, e As EventArgs) Handles NumericMaskRadius.ValueChanged
        EditPreviewControl.BrushRadiusPx = NumericMaskRadius.Value
    End Sub

    Private Sub Button8_Click_2(sender As Object, e As EventArgs) Handles ButtonShrinkMask.Click
        Dim geom = Selected_Shape.IR_Geometry
        RemoveNeighborVerticesOnce(Selected_Shape.MaskedVertices, geom.GetTriangles(), geom.VertexCount)
        Process_render_Changes(False)
    End Sub


    Private Sub TrackBar1_Scroll(sender As Object, e As EventArgs) Handles TrackBar1.ValueChanged
        If IsNothing(Selected_Shape) Then Exit Sub
        Selected_Shape.WireAlpha = CSng(TrackBar1.Value)
        RequestPreviewRedraw()
    End Sub

    Private Sub Button9_Click(sender As Object, e As EventArgs) Handles ButonMatBackToOriginal.Click
        Dim prefix = MaterialsPrefix
        Dim combinado = Path.Combine(MaterialPathTextbox.Text.Replace("ManoloCloned\", "", StringComparison.OrdinalIgnoreCase), ComboBoxMaterials.SelectedItem)
        Dim fullpath = FO4UnifiedMaterial_Class.CorrectMaterialPath(combinado)
        If FilesDictionary_class.Dictionary.ContainsKey(fullpath) = False Then
            MsgBox("Original material not found in files.", vbCritical, "Error")
            Exit Sub
        End If
        fullpath = fullpath.StripPrefix(prefix)
        Selected_Shape.RelatedMaterial.path = fullpath
        Lee_Materials()

        Lee_Comboselected_Material(combinado.Correct_Path_Separator)
        Iniciado_Edit()
    End Sub

    Private Sub Editor_Form_Load(sender As Object, e As EventArgs) Handles Me.Load
        ColorComboBox1.Rellena()
        If SkeletonInstance.Default.HasSkeleton = False Then GroupBox9.Enabled = False
    End Sub

    Private Const RotationConversion As Single = (180 / Math.PI)
    Private Sub TreeViewSkeleton_AfterSelect(sender As Object, e As TreeViewEventArgs) Handles TreeViewSkeleton.AfterSelect
        Update_Bone_Sliders()
    End Sub
    Dim pose_is_Edited As Boolean = False
    Private Sub Update_Bone_Sliders()
        _Prevent_Changes = True
        Dim cual = TreeViewSkeleton.SelectedNode
        GroupBox10.Enabled = Not IsNothing(cual)

        Dim Bone As HierarchiBone_class = Nothing
        If Not IsNothing(cual) Then Bone = SkeletonInstance.Default.SkeletonDictionary(cual.Text)

        If IsNothing(Bone) Then
            Selected_Pose_Transform = Nothing
        Else
            If Selected_Pose.Transforms.TryGetValue(Bone.BoneName, Selected_Pose_Transform) = False Then
                Dim nuevo As New PoseTransformData
                Selected_Pose.Transforms.Add(Bone.BoneName, nuevo)
                Selected_Pose_Transform = nuevo
            End If
        End If

        If IsNothing(Bone) OrElse IsNothing(Bone.DeltaTransform) Then
            Update_Trackbar_max(100, 180, 10)
        Else
            Dim degs = Transform_Class.Matrix33ToBSRotation(Bone.DeltaTransform.Rotation)
            Dim MaxT As Double = Math.Max(100, Math.Max(Math.Abs(Bone.DeltaTransform.Translation.X),
                                                        Math.Max(Math.Abs(Bone.DeltaTransform.Translation.Y),
                                                                 Math.Abs(Bone.DeltaTransform.Translation.Z))))
            Dim MaxRot As Double = Math.Max(180, Math.Max(Math.Abs(degs.X * RotationConversion),
                                                          Math.Max(Math.Abs(degs.Y * RotationConversion),
                                                                   Math.Abs(degs.Z * RotationConversion))))
            Dim MaxScale As Double = Math.Max(10, Math.Abs(Bone.DeltaTransform.Scale))

            Update_Trackbar_max(MaxT, MaxRot, MaxScale)
            TrackBar2.Value = Bone.DeltaTransform.Translation.X
            TrackBar3.Value = Bone.DeltaTransform.Translation.Y
            TrackBar4.Value = Bone.DeltaTransform.Translation.Z
            TrackBar5.Value = degs.X * RotationConversion
            TrackBar6.Value = degs.Y * RotationConversion
            TrackBar7.Value = degs.Z * RotationConversion
            TrackBar8.Value = Bone.DeltaTransform.Scale
        End If
        UPdate_Pose_Buttons()
        _Prevent_Changes = False
    End Sub


    Private Sub UPdate_Pose_Buttons()
        ButtonClearBoneTransform.Enabled = Not IsNothing(Selected_Pose_Transform) AndAlso Selected_Pose_Transform.Isidentity = False
        ButtonReloadBonePose.Enabled = Not IsNothing(ComboSelected_Pose) And pose_is_Edited
        ButtonClearPoseTransforms.Enabled = Not IsNothing(Selected_Pose) AndAlso Selected_Pose.Transforms.Any(Function(pf) Not pf.Value.Isidentity)
        ButtonReloadPose.Enabled = Not IsNothing(ComboSelected_Pose) And pose_is_Edited

        PoseSaveAsButton.Enabled = Not IsNothing(Selected_Pose)
        PoseSaveButton.Enabled = Not IsNothing(ComboSelected_Pose) AndAlso (ComboSelected_Pose.Source = Poses_class.Pose_Source_Enum.BodySlide Or ComboSelected_Pose.Source = Poses_class.Pose_Source_Enum.WardrobeManager) AndAlso Not IsNothing(Selected_Pose) AndAlso pose_is_Edited AndAlso Selected_Pose.Transforms.Any(Function(pf) Not pf.Value.Isidentity)
        PoseBakeButton.Enabled = Not SingleBoneCheck.Checked AndAlso Not IsNothing(Selected_Pose) AndAlso Not IsNothing(ComboSelected_Pose) AndAlso Selected_Pose.Transforms.Any(Function(pf) Not pf.Value.Isidentity)
        PoseUnBakeButton.Enabled = Not SingleBoneCheck.Checked AndAlso Not IsNothing(Selected_Pose) AndAlso Not IsNothing(ComboSelected_Pose) AndAlso Selected_Pose.Transforms.Any(Function(pf) Not pf.Value.Isidentity)
        PoseBakeShapeButton.Enabled = Not SingleBoneCheck.Checked AndAlso Not IsNothing(Selected_Pose) AndAlso Not IsNothing(ComboSelected_Pose) AndAlso Selected_Pose.Transforms.Any(Function(pf) Not pf.Value.Isidentity)
        PoseUnBakeShapeButton.Enabled = Not SingleBoneCheck.Checked AndAlso Not IsNothing(Selected_Pose) AndAlso Not IsNothing(ComboSelected_Pose) AndAlso Selected_Pose.Transforms.Any(Function(pf) Not pf.Value.Isidentity)
        PoseDeleteButton.Enabled = Not IsNothing(ComboSelected_Pose) AndAlso ComboSelected_Pose.Source <> Poses_class.Pose_Source_Enum.None

    End Sub





    Private Sub Update_Trackbar_max(MaxT As Double, MaxRot As Double, MaxScale As Double)
        TrackBar2.Minimum = -MaxT : TrackBar2.Maximum = MaxT : TrackBar2.Value = 0
        TrackBar3.Minimum = -MaxT : TrackBar3.Maximum = MaxT : TrackBar3.Value = 0
        TrackBar4.Minimum = -MaxT : TrackBar4.Maximum = MaxT : TrackBar4.Value = 0
        TrackBar5.Minimum = -MaxRot : TrackBar5.Maximum = MaxRot : TrackBar5.Value = 0
        TrackBar6.Minimum = -MaxRot : TrackBar6.Maximum = MaxRot : TrackBar6.Value = 0
        TrackBar7.Minimum = -MaxRot : TrackBar7.Maximum = MaxRot : TrackBar7.Value = 0
        TrackBar8.Minimum = 0.1 : TrackBar8.Maximum = MaxScale : TrackBar8.Value = 1
    End Sub

    Private Sub ComboBoxPoses_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxPoses.SelectedIndexChanged
        If ComboBoxPoses.SelectedIndex = -1 Then
            Selected_Pose = Nothing
            ComboSelected_Pose = Nothing
        Else
            ComboSelected_Pose = WM_SliderPresets.Poses(ComboBoxPoses.SelectedItem.ToString)
            Selected_Pose = ComboSelected_Pose.Clone
        End If
        Selected_Pose_Transform = Nothing
        Render_Pose_Change(False)
    End Sub

    Private Sub CheckBox1_CheckedChanged_1(sender As Object, e As EventArgs) Handles RecalculateNormalsCheck.CheckedChanged
        EditPreviewControl.Model.RecalculateNormals = RecalculateNormalsCheck.Checked
        ' ⛔ ESTA LÍNEA FALTABA Y POR ESO LA CASILLA NO SE ACORDABA. La misma casilla tiene CUATRO
        ' escritores —el form principal de WM (Wardrobe_Manager_Form:3065), el rig de luces compartido
        ' (FO4_Base_Library\LightRigForm:801) y el de NPC Manager— y los otros tres persisten en
        ' `Config_App.Setting_RecalculateNormals`. Éste sólo tocaba el modelo del preview, así que
        ' apagarla desde el editor duraba hasta cerrar la ventana y encima dejaba el ajuste global
        ' contradiciendo lo que mostraba la casilla.
        Config_App.Current.Setting_RecalculateNormals = RecalculateNormalsCheck.Checked
        ' A reload, not the morphs alone: the box decides what the extraction leaves and whether the stage keeps the NIF's bytes (user decision 5-nov-2026).
        Dim recarga = RenderDirtyFlags.Force
#If DEBUG Then
        ' WmMismaEscenaGate --ola7g [r2-8 box reload]: the box reapplies the morphs alone.
        If WM_RenderExtensions.GateMutantOn("editor-box-morphs-only") Then recarga = RenderDirtyFlags.Morphs
#End If
        EditPreviewControl.ForceRerender(recarga)
    End Sub
    Private WithEvents ScrollTimer As New Timer() With {.Interval = 500, .Enabled = False}
    Private pendingValue As Boolean = False

    Public Sub New()

        ' Esta llamada es exigida por el dise?ador.
        InitializeComponent()
        ' The one preview control, configured once (ola 7g round 2, p7g-05): see EditPreviewControl.
        ConfigurarPreview()


        ' SAM (ScreenArcher Menu) is a Fallout 4 mod, so "Save for screen archer" only makes sense for
        ' FO4; on Skyrim SSE force the toggle off and disable it (Enabled set before Checked so the
        ' CheckedChanged guard sees the right state and does not clobber the persisted FO4 preference).
        Dim isFo4 As Boolean = Config_App.Current.Game = Config_App.Game_Enum.Fallout4
        CheckBoxSaveSAF.Enabled = isFo4
        CheckBoxSaveSAF.Checked = isFo4 AndAlso WM_Config.Current.Setting_ExportSam
        CheckBoxRenderFloor.Checked = Config_App.Current.Settings_RenderGrid.Enabled
        'ThemeManager.SetTheme(Config_App.Current.theme, Me)
        ' Agregue cualquier inicializaci?n despu?s de la llamada a InitializeComponent().

    End Sub

    Private Sub ScrollTimer_Tick(sender As Object, e As EventArgs) Handles ScrollTimer.Tick
        If pendingValue Then
            Update_Pose_Changes_FromTrackbar()
            pendingValue = False
        End If
    End Sub
    Private Sub TrackBar2_Scroll(sender As Object, e As EventArgs) Handles TrackBar2.ValueChanged, TrackBar3.ValueChanged, TrackBar4.ValueChanged, TrackBar5.ValueChanged, TrackBar6.ValueChanged, TrackBar7.ValueChanged, TrackBar8.ValueChanged
        If _Prevent_Changes Then Exit Sub
        pendingValue = True
        If Not ScrollTimer.Enabled Then ScrollTimer.Start()
    End Sub

    Private Sub TrackBar2_Ended(sender As Object, e As EventArgs) Handles TrackBar2.DragEnded, TrackBar3.DragEnded, TrackBar4.DragEnded, TrackBar5.DragEnded, TrackBar6.DragEnded, TrackBar7.DragEnded, TrackBar8.DragEnded
        If _Prevent_Changes Then Exit Sub
        If pendingValue Then
            Update_Pose_Changes_FromTrackbar()
            pendingValue = False
        End If
        ScrollTimer.Stop()
    End Sub
    Private Sub Update_Pose_Changes_FromTrackbar()
        If IsNothing(Selected_Pose_Transform) Then Exit Sub
        Selected_Pose_Transform.X = TrackBar2.Value
        Selected_Pose_Transform.Y = TrackBar3.Value
        Selected_Pose_Transform.Z = TrackBar4.Value
        Selected_Pose_Transform.Yaw = TrackBar5.Value / RotationConversion
        Selected_Pose_Transform.Pitch = TrackBar6.Value / RotationConversion
        Selected_Pose_Transform.Roll = TrackBar7.Value / RotationConversion
        Selected_Pose_Transform.Scale = TrackBar8.Value
        Render_Pose_Change(True)
    End Sub



    Private Sub Button7_Click_1(sender As Object, e As EventArgs) Handles ButtonReloadPose.Click
        If IsNothing(ComboSelected_Pose) Then
            Selected_Pose = Nothing
        Else
            Selected_Pose = ComboSelected_Pose.Clone
        End If
        Selected_Pose_Transform = Nothing
        Render_Pose_Change(False)
    End Sub

    Private Sub Button15_Click(sender As Object, e As EventArgs) Handles ButtonClearPoseTransforms.Click
        If IsNothing(Selected_Pose) Then
            Selected_Pose = Nothing
        Else
            Selected_Pose.Transforms.Clear()
        End If
        Selected_Pose_Transform = Nothing
        Render_Pose_Change(Nothing)
    End Sub

    Private Sub Button14_Click(sender As Object, e As EventArgs) Handles ButtonClearBoneTransform.Click
        If Not IsNothing(Selected_Pose_Transform) Then
            Selected_Pose_Transform.Roll = 0
            Selected_Pose_Transform.Pitch = 0
            Selected_Pose_Transform.Yaw = 0
            Selected_Pose_Transform.X = 0
            Selected_Pose_Transform.Y = 0
            Selected_Pose_Transform.Z = 0
            Selected_Pose_Transform.Scale = 1
            ' ⛔ EL PER-EJE TAMBIEN. `Isidentity` mira ScaleX/Y/Z (PoseClasses), asi que sin esto
            ' "Clear bone transform" dejaba el hueso escalado, el boton habilitado, la pose contando
            ' como NO identidad para Save/Bake, y el XML compartido con BodySlide re-escrito con el
            ' scaleX viejo. Antes no se notaba porque nada en WM llenaba esos campos; hoy los llenan
            ' `LeerPerEje` (lector del XML) y `Poses_class.Clone`.
            Selected_Pose_Transform.ScaleX = 1
            Selected_Pose_Transform.ScaleY = 1
            Selected_Pose_Transform.ScaleZ = 1
            Render_Pose_Change(True)
        End If

    End Sub

    Private Sub Button7_Click_2(sender As Object, e As EventArgs) Handles Button7.Click
        Dim combinado = OutDirTextbox.Text.Replace("ManoloCloned\", "", StringComparison.OrdinalIgnoreCase)
        Dim fullpath = combinado.Correct_Path_Separator
        OutDirTextbox.Text = fullpath          ' its TextChanged gives it to the project
        Button7.Enabled = False
    End Sub
    Private Sub Button9_Click_1(sender As Object, e As EventArgs) Handles PoseUnBakeButton.Click
        If MsgBox("Are you sure you want to un-bake the pose in the mesh. This will modify the nif vertex positions", vbYesNo, "Warning") = MsgBoxResult.Yes Then
            EditPreviewControl.Model.BakeOrInvertPose(True)
            Iniciado_Edit()
            Process_render_Changes(True)
        End If

    End Sub
    Private Sub Render_Pose_Change(Edited As Boolean?)
        If Not IsNothing(Edited) Then pose_is_Edited = Edited
        ' Cloth-bone injection over the current shape set (state may have shifted).
        SkeletonInstance.Default.PrepareForShapes(Selected_Slider.Shapes)
        ' Apply the edited pose explicitly. Selected_Pose is the same object reference (only
        ' its internal transforms were edited), so Update_Render's reference-equality check
        ' would miss it — we apply here and mark Pose dirty so the pipeline recomputes.
        SkeletonInstance.Default.ApplyPose(Selected_Pose)
        Update_Bone_Sliders()
        EditPreviewControl.Intent.MarkDirty(RenderDirtyFlags.Pose)
        Process_render_Changes(False)
    End Sub
    Private Sub Process_render_Changes(Force As Boolean)
        EditPreviewControl.Model.Floor.Enabled = CheckBoxRenderFloor.Checked
        ' The editor mutates Selected_Preset IN PLACE (the per-slider trackbars set presetItem.Value, and
        ' the preset combo rebuilds the SAME SlidersPreset_Class object in Actualiza_Preset), so it keeps
        ' the same object reference across edits. Update_Render's skipPresetApply check is reference-based
        ' (prevPreset Is Preset) so it can't see the in-place mutation and skips SetPreset — leaving each
        ' slider's Current_Setting (what SliderMorphResolver reads) stale, so slider/preset edits never
        ' rendered. Re-apply the working preset here so the editor's render always reflects current values.
        ' (Idempotent; SetPreset just re-copies preset values into Current_Setting. Harmless on pose-only
        ' renders, and the main form is unaffected — it uses its own render path with distinct presets.)
        If Selected_Slider IsNot Nothing Then Selected_Slider.SetPreset(Selected_Preset, Selected_size)
        ' edited: the editor mutates the set's data in place (sliders, masks, zaps, the working preset) - a content change WM's
        ' comparison cannot see (round 6, tr-11)
        EditPreviewControl.Update_Render(Selected_Slider, Force, Selected_Preset, Selected_Pose, Selected_size, edited:=True)
    End Sub

    Private Sub PoseBakeButton_Click(sender As Object, e As EventArgs) Handles PoseBakeButton.Click
        If MsgBox("Are you sure you want to bake the pose in the mesh. This will modify the nif vertex positions", vbYesNo, "Warning") = MsgBoxResult.Yes Then
            EditPreviewControl.Model.BakeOrInvertPose(False)
            Iniciado_Edit()
            Process_render_Changes(True)
            Dim None_key1 = WM_SliderPresets.Poses.FirstOrDefault(Function(pf) pf.Value.Source = Poses_class.Pose_Source_Enum.None).Key
            If None_key1 IsNot Nothing Then ComboBoxPoses.SelectedIndex = ComboBoxPoses.Items.IndexOf(None_key1)
        End If
    End Sub

    Private Sub PoseBakeShapeButton_Click(sender As Object, e As EventArgs) Handles PoseBakeShapeButton.Click
        If MsgBox("Are you sure you want to bake the pose in the shape. This will modify the shape vertex positions", vbYesNo, "Warning") = MsgBoxResult.Yes Then
            EditPreviewControl.Model.BakeOrInvertPose(Selected_Shape, False)
            Iniciado_Edit()
            Process_render_Changes(True)
            Dim None_key2 = WM_SliderPresets.Poses.FirstOrDefault(Function(pf) pf.Value.Source = Poses_class.Pose_Source_Enum.None).Key
            If None_key2 IsNot Nothing Then ComboBoxPoses.SelectedIndex = ComboBoxPoses.Items.IndexOf(None_key2)
        End If
    End Sub

    Private Sub PoseUnBakeShapeButton_Click(sender As Object, e As EventArgs) Handles PoseUnBakeShapeButton.Click
        If MsgBox("Are you sure you want to un-bake the pose in the shape. This will modify the shape vertex positions", vbYesNo, "Warning") = MsgBoxResult.Yes Then
            EditPreviewControl.Model.BakeOrInvertPose(Selected_Shape, True)
            Iniciado_Edit()
            Process_render_Changes(True)
        End If

    End Sub

    Private Sub PoseDeleteButton_Click(sender As Object, e As EventArgs) Handles PoseDeleteButton.Click
        If IsNothing(ComboSelected_Pose) Then Exit Sub
        Dim nombre = ComboSelected_Pose.Name
        Dim filename = ComboSelected_Pose.Filename
        Dim Tipo = ComboSelected_Pose.Source
        If nombre <> "" Then
            SavePoseXML(filename, nombre, True, Tipo)
        End If
    End Sub

    Private Sub PoseSaveButton_Click(sender As Object, e As EventArgs) Handles PoseSaveButton.Click
        If IsNothing(ComboSelected_Pose) Then Exit Sub
        Dim nombre = ComboSelected_Pose.Name
        Dim filename = ComboSelected_Pose.Filename
        Dim Tipo = Poses_class.Pose_Source_Enum.WardrobeManager
        If nombre <> "" Then
            SavePoseXML(filename, nombre, False, Tipo)
        End If
    End Sub

    Private Sub PoseSaveAsButton_Click(sender As Object, e As EventArgs) Handles PoseSaveAsButton.Click
        Dim nombre = InputBox("Pose name ", "Pose_Name", "")
        Dim filename = Path.Combine(Wardrobe_Manager_Form.Directorios.PosesBSRoot, "WardrobeManagerPoses.xml")
        Dim Tipo = Poses_class.Pose_Source_Enum.WardrobeManager
        If nombre <> "" Then
            SavePoseXML(filename, nombre, False, Tipo)
        End If
    End Sub

    Private Sub ButtonReloadBonePose_Click(sender As Object, e As EventArgs) Handles ButtonReloadBonePose.Click
        If Not IsNothing(Selected_Pose_Transform) Then
            If Not IsNothing(ComboSelected_Pose) Then
                Dim cloned = ComboSelected_Pose.Clone
                Dim key As String
                key = TreeViewSkeleton.SelectedNode?.Text

                Dim value As PoseTransformData = Nothing

                If Not String.IsNullOrEmpty(key) AndAlso cloned.Transforms.TryGetValue(key, value) Then
                    Dim TR As New Transform_Class(value, cloned.Source)
                    Dim degs = Transform_Class.Matrix33ToBSRotation(TR.Rotation)
                    Selected_Pose_Transform.Roll = degs.Z
                    Selected_Pose_Transform.Pitch = degs.Y
                    Selected_Pose_Transform.Yaw = degs.X
                    Selected_Pose_Transform.X = TR.Translation.X
                    Selected_Pose_Transform.Y = TR.Translation.Y
                    Selected_Pose_Transform.Z = TR.Translation.Z
                    Selected_Pose_Transform.Scale = TR.Scale
                    ' Idem el clear: sin estas tres, "Reload bone pose" restauraba todo MENOS la
                    ' escala per-eje y dejaba la del hueso anterior.
                    Selected_Pose_Transform.ScaleX = TR.ScaleVector.X
                    Selected_Pose_Transform.ScaleY = TR.ScaleVector.Y
                    Selected_Pose_Transform.ScaleZ = TR.ScaleVector.Z
                    Render_Pose_Change(True)
                End If
            End If
        End If
    End Sub

    Private Sub CheckBoxSaveSAF_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBoxSaveSAF.CheckedChanged
        If IsNothing(Selected_Slider) Then Exit Sub
        ' Only persist user-driven changes. When disabled (non-FO4 game) the unchecked state is the
        ' programmatic force-off above and must NOT overwrite the saved FO4 preference.
        If Not CheckBoxSaveSAF.Enabled Then Return
        WM_Config.Current.Setting_ExportSam = CheckBoxSaveSAF.Checked

    End Sub

    Private Sub CheckBoxZappedShapes_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBoxZappedShapes.CheckedChanged
        If IsNothing(Selected_Slider) Then Exit Sub
        Selected_Slider.KeepZappedShapes = CheckBoxZappedShapes.Checked
        Iniciado_Edit()
    End Sub

    Private Sub Button9_Click_2(sender As Object, e As EventArgs) Handles Button9.Click
        EditPreviewControl.ResetCamera(True)
    End Sub

    Private Sub CheckBoxPreventMorph_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBoxPreventMorph.CheckedChanged
        If IsNothing(Selected_Slider) Then Exit Sub
        Selected_Slider.PreventMorphFile = CheckBoxPreventMorph.Checked
        Iniciado_Edit()
    End Sub

    Private Sub TextBox2_TextChanged(sender As Object, e As EventArgs) Handles TextBox2.TextChanged
        If Not IsNothing(Selected_Slider) AndAlso Selected_Slider.DescriptionValue <> TextBox2.Text Then
            Selected_Slider.DescriptionValue = TextBox2.Text
            Iniciado_Edit()
        End If
    End Sub

    Private Sub LabelOScale_Click(sender As Object, e As EventArgs)

    End Sub
    Private _Prevent_Changes As Boolean = True

    Private Sub CheckBoxGenweight_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBoxGenweight.CheckedChanged
        If Not IsNothing(Selected_Slider) Then
            Selected_Slider.GenWeights = CheckBoxGenweight.Checked
            Iniciado_Edit()
        End If
    End Sub

    ''' <summary>Bandera de la REVERSIÓN de la talla, para que el <c>SelectedIndexChanged</c> que dispara
    ''' restaurar el índice no se procese como un cambio del usuario. Y el índice anterior, que es lo que
    ''' se restaura. Arranca en −1: el primer cambio (el que siembra el combo al abrir el editor) pasa sin
    ''' preguntar, que es lo correcto — ahí todavía no hay nada editado.</summary>
    Private _revirtiendoTalla As Boolean
    Private _indiceTallaPrevio As Integer = -1

    Private Sub ComboBoxSize_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxSize.SelectedIndexChanged
        If _revirtiendoTalla Then Exit Sub
        Dim previo = _indiceTallaPrevio
        _indiceTallaPrevio = ComboBoxSize.SelectedIndex
        ' Cambiar la talla RE-SIEMBRA el preset (ver `ConfirmarDescarteDePreset`), así que si hay valores
        ' sin guardar se pregunta — y si el usuario dice que no, se vuelve a la talla anterior en vez de
        ' dejar el combo mostrando una y el modelo en otra.
        If previo >= 0 AndAlso previo <> ComboBoxSize.SelectedIndex AndAlso Not ConfirmarDescarteDePreset() Then
            _revirtiendoTalla = True
            Try
                ComboBoxSize.SelectedIndex = previo
                _indiceTallaPrevio = previo
            Finally
                _revirtiendoTalla = False
            End Try
            Exit Sub
        End If
        Selected_size = EffectiveSize(ComboBoxSize.SelectedIndex)
        Actualiza_Preset()
        Process_render_Changes(False)
    End Sub

    Private Sub ButtonClickAll_Click(sender As Object, e As EventArgs) Handles ButtonClickAll.Click
        If IsNothing(Selected_Shape) Then Exit Sub

        If ComboBoxAllXYZ.SelectedIndex = -1 Then
            MsgBox("Select a direction first.", vbExclamation, "Mask")
            Exit Sub
        End If

        If Selected_Shape.MaskedVertices.Count = 0 Then
            MsgBox("You need at least one masked vertex as reference.", vbExclamation, "Mask")
            Exit Sub
        End If

        Dim vertsToProcess As HashSet(Of Integer) = GetDirectionalVerticesFromCurrentMask(ComboBoxAllXYZ.SelectedIndex)
        If vertsToProcess.Count = 0 Then Exit Sub

        If RadioButton1.Checked Then
            ' MASK
            Selected_Shape.MaskedVertices.UnionWith(vertsToProcess)
        Else
            ' UNMASK
            Selected_Shape.MaskedVertices.ExceptWith(vertsToProcess)
        End If

        Process_render_Changes(False)
    End Sub
    Private Function GetDirectionalVerticesFromCurrentMask(directionIndex As Integer) As HashSet(Of Integer)
        Dim result As New HashSet(Of Integer)

        If IsNothing(Selected_Shape) Then Return result
        If Selected_Shape.MaskedVertices.Count = 0 Then Return result
        If IsNothing(Selected_Shape.RelatedNifShape) Then Return result

        ' Use skinned/posed world-space positions (what the user sees: with the eye term of the preview's camera, D4,
        ' SkinningHelper.DrawnPositions); fall back to NIF bind-pose
        Dim positions As Vector3()
        Dim geomMesh = EditPreviewControl?.Model?.meshes.FirstOrDefault(Function(m) m.MeshData.Shape Is Selected_Shape)
        If geomMesh IsNot Nothing AndAlso geomMesh.MeshData.Meshgeometry.Vertices IsNot Nothing AndAlso geomMesh.MeshData.Meshgeometry.Vertices.Length > 0 Then
            Dim ojo = EditPreviewControl.camera.GetEyePosition()
            Dim sv = SkinningHelper.DrawnPositions(geomMesh.MeshData.Meshgeometry, New OpenTK.Mathematics.Vector3d(ojo.X, ojo.Y, ojo.Z))
            positions = sv.Select(Function(v) New Vector3(CSng(v.X), CSng(v.Y), CSng(v.Z))).ToArray()
        Else
            ' Polymorphic vertex positions via adapter (works for BSTriShape and NiTriShape families).
            Dim bv = Selected_Shape.IR_Geometry.GetVertexPositions()
            If bv Is Nothing OrElse bv.Count = 0 Then Return result
            positions = bv.Select(Function(v) New Vector3(v.X, v.Y, v.Z)).ToArray()
        End If

        ' Above/Below and Left/Right use camera-relative axes so the result always matches what
        ' the user sees on screen regardless of camera angle or NIF local coordinate conventions.
        ' Front/Back keep world-Y (character anatomical front/back, independent of camera angle).
        Dim cam = EditPreviewControl?.camera
        Dim screenUp As Vector3 = If(cam IsNot Nothing, cam.upPlane, Vector3.UnitZ)
        Dim screenRight As Vector3 = If(cam IsNot Nothing, cam.right, Vector3.UnitX)
        ' Forward points from scene toward camera eye; higher dot = closer to viewer.
        Dim screenForward As Vector3 = If(cam IsNot Nothing, cam.Forward, -Vector3.UnitY)

        ' Determine projection axis and selection direction (True = select >= limit, False = select <= limit)
        Dim axis As Vector3
        Dim selectHigh As Boolean
        Select Case directionIndex
            Case 0 : axis = screenUp : selectHigh = True     ' Above: from lowest screen-up point of mask, select upward
            Case 1 : axis = screenUp : selectHigh = False    ' Below: from highest screen-up point of mask, select downward
            Case 2 : axis = screenRight : selectHigh = False ' Left:  from rightmost screen-right point, select leftward
            Case 3 : axis = screenRight : selectHigh = True  ' Right: from leftmost screen-right point, select rightward
            Case 4 : axis = screenForward : selectHigh = True  ' Front: from deepest masked point, extend toward camera
            Case 5 : axis = screenForward : selectHigh = False ' Back:  from closest masked point, extend away from camera
            Case Else : Return result
        End Select

        ' Project all vertices onto the axis once
        Dim projections(positions.Length - 1) As Single
        For i = 0 To positions.Length - 1
            projections(i) = Vector3.Dot(positions(i), axis)
        Next

        ' Find the limit from the masked vertices
        ' selectHigh=True  ? limit = MIN projection (extend from the lowest masked point upward/rightward)
        ' selectHigh=False ? limit = MAX projection (extend from the highest masked point downward/leftward)
        Dim limit As Single = 0
        Dim first As Boolean = True
        For Each idx In Selected_Shape.MaskedVertices
            Dim v As Single = projections(idx)
            If first Then
                limit = v : first = False
            ElseIf selectHigh AndAlso v < limit Then
                limit = v
            ElseIf Not selectHigh AndAlso v > limit Then
                limit = v
            End If
        Next

        ' Select vertices on the correct side of the limit
        For i = 0 To positions.Length - 1
            If selectHigh Then
                If projections(i) >= limit Then result.Add(i)
            Else
                If projections(i) <= limit Then result.Add(i)
            End If
        Next

        Return result
    End Function

    Private Sub CheckBox1_CheckedChanged_2(sender As Object, e As EventArgs) Handles CheckBoxRenderFloor.CheckedChanged
        If IsNothing(EditPreviewControl) Then Exit Sub
        If IsNothing(EditPreviewControl.Model) Then Exit Sub
        If IsNothing(EditPreviewControl.Model.Floor) Then Exit Sub
        EditPreviewControl.Model.Floor.Enabled = CheckBoxRenderFloor.Checked
        EditPreviewControl.RefreshRender()
    End Sub
    Private Sub DisposeLastBitmap()
        If Not IsNothing(GrayScaleTrackbar1) AndAlso GrayScaleTrackbar1.BackgroundImage Is Last_BMP Then
            GrayScaleTrackbar1.BackgroundImage = Nothing
        End If

        If Not IsNothing(Last_BMP) Then
            Last_BMP.Dispose()
            Last_BMP = Nothing
        End If

        Last_BMP_Name = ""
    End Sub

    Private Sub Button10_Click_1(sender As Object, e As EventArgs) Handles Button10.Click
        Try
            If IsNothing(Selected_Slider) Then Exit Sub
            Dim min As Double = 0

            For Each mesha In EditPreviewControl.Model.meshes
                SkinningHelper.ComputeWorldBounds(mesha.MeshData.Meshgeometry)
                Dim minz = mesha.MeshData.Meshgeometry.Minv.Z
                If -minz > min Then min = -minz
            Next
            min = Math.Max(0, Math.Round(min, 2))
            If min <> HHNumericUpDown.Value Then
                If MsgBox("Auto High Heel figure is " + min.ToString + " change the value?", vbYesNo, "Auto High Heel determination") = MsgBoxResult.Yes Then
                    HHNumericUpDown.Value = ClampHH(CDec(min))
                End If
            Else
                MsgBox("Auto High Heel matches current value.", vbOKOnly, "Auto High Heel determination")
            End If
        Catch ex As Exception
            MsgBox("Auto High Heel Could not be completed.", vbOKOnly + vbCritical, "Auto High Heel determination")
        End Try

    End Sub




    Private Sub ButtonSplitShape_Click(sender As Object, e As EventArgs) Handles ButtonSplitShape.Click
        If Not SplitShapeHelper.CanSplit(Selected_Shape) Then
            MsgBox("Select a shape that has masked vertices.", vbInformation, "Split Shape")
            Exit Sub
        End If
        Dim totalVerts = Selected_Shape.IR_Geometry.VertexCount
        Dim maskedCount = Selected_Shape.MaskedVertices.Count
        Dim msg = $"Split '{Selected_Shape.Target}' into two shapes?" & vbCrLf &
                  "  - Original keeps the non-fully-masked geometry and the cut border." & vbCrLf &
                  $"  - New shape '{Selected_Shape.Target}_Split' gets fully masked triangles." & vbCrLf & vbCrLf &
                  "Triangles touching both groups stay on the original shape to avoid a visible gap. Changes stay in memory until you save."
        If MsgBox(msg, vbYesNo + vbQuestion, "Split Shape") <> MsgBoxResult.Yes Then Exit Sub
        Try
            Dim origShapeIdx = Selected_Slider.Shapes.IndexOf(Selected_Shape)
            Dim ajenos = SplitShapeHelper.Split(Selected_Shape, Selected_Slider)
            ' Invalidate cached shape-slider lookups (morphs, OSD blocks changed by split)
            Selected_Slider.InvalidateShapeDataLookupCache()
            Selected_Slider.RebuildShapeDataLookupCache()
            ' The split shape is inserted right after the original in Shapes
            Dim splitShape = Selected_Slider.Shapes(origShapeIdx + 1)
            ComboBoxShapes.Items.Insert(ComboBoxShapes.SelectedIndex + 1, splitShape.Nombre)
            ButtonRemoveSHape.Enabled = ComboBoxShapes.Items.Count > 1
            ButtonRenameShape.Enabled = ComboBoxShapes.Items.Count > 0
            Iniciado_Edit()
            Process_render_Changes(True)
            ' Despues del refresco: un MsgBox bombea mensajes y no puede ver el editor a medio actualizar.
            If ajenos > 0 Then MsgBox(TextoAnimacionAjena(ajenos), vbOKOnly + vbInformation, "Split Shape")
        Catch ex As Exception
            MsgBox("Split failed: " & ex.Message, vbCritical, "Split Shape")
        End Try
    End Sub
    ''' <summary>Aviso comun de Split y Clone: bloques de secuencia que matchean a la shape por nombre pero cuyo
    ''' controller es de otro objeto (Nifcontent_Class_Manolo.CopiarAnimacionAlClon no los duplica).</summary>
    Private Shared Function TextoAnimacionAjena(n As Integer) As String
        Return $"{n} animation entr{If(n = 1, "y", "ies")} of this shape {If(n = 1, "is", "are")} driven by controllers that belong to other objects and {If(n = 1, "was", "were")} not copied to the new shape."
    End Function

    Private Shared Function SafeNormalize(v As Vector3) As Vector3
        If v.LengthSquared <= 0.000001F Then Return Vector3.Zero
        Return Vector3.Normalize(v)
    End Function

    Private Shared Function BuildInflateDeltaLocal(localNormal As Vector3, axisAmounts As Vector3) As Vector3
        Dim n = SafeNormalize(localNormal)
        If n.LengthSquared <= 0.000001F Then Return Vector3.Zero

        Dim amount As Single =
        (n.X * n.X) * axisAmounts.X +
        (n.Y * n.Y) * axisAmounts.Y +
        (n.Z * n.Z) * axisAmounts.Z

        Return n * amount
    End Function

    Private Sub ButtonMergeShapes_Click(sender As Object, e As EventArgs) Handles ButtonMergeShapes.Click
        If IsNothing(Selected_Shape) OrElse IsNothing(Selected_Slider) Then Exit Sub
        If Selected_Slider.Shapes.Count < 2 Then
            MsgBox("Need at least two shapes to merge.", vbInformation, "Merge Shapes")
            Exit Sub
        End If
        Using frm As New MergeShapes_Form(Selected_Shape, Selected_Slider)
            If frm.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
            Try
                ' By position, before the merge takes them out of the project: two shapes can have one name.
                Dim idxDonantes = frm.DonorShapes.Select(Function(d) Selected_Slider.Shapes.IndexOf(d)).OrderByDescending(Function(i) i).ToList()
                If Not MergeShapesHelper.Merge(frm.TargetShape, frm.DonorShapes, Selected_Slider, Function(s) PuedeRecibirDatos(s)) Then Exit Sub
                ' Invalidate cached shape-slider lookups (morphs, OSD blocks changed by merge)
                Selected_Slider.InvalidateShapeDataLookupCache()
                Selected_Slider.RebuildShapeDataLookupCache()
                ' Clear stale meshes immediately so the render timer can't draw removed donors (and the next render reloads)
                EditPreviewControl.WM_RequestReload()
                ' Remove donor entries from combobox
                For Each idx In idxDonantes
                    ComboBoxShapes.Items.RemoveAt(idx)
                Next
                ComboBoxShapes.SelectedIndex = Selected_Slider.Shapes.IndexOf(frm.TargetShape)
                ButtonRemoveSHape.Enabled = ComboBoxShapes.Items.Count > 1
                ButtonRenameShape.Enabled = ComboBoxShapes.Items.Count > 0
                _LastBonesSignature = ""
                _LastSliderLayoutSignature = ""
                Lee_Bones()
                Iniciado_Edit()
                Process_render_Changes(True)
            Catch ex As Exception
                MsgBox("Merge failed: " & ex.Message, vbCritical, "Merge Shapes")
            End Try
        End Using
    End Sub

    ''' <summary>La herramienta de capas y oclusion (Layering_Form): trabaja sobre una copia en memoria y al aceptar deja en este proyecto, tambien
    ''' en memoria, sus sliders, los pesos copiados o la mascara. Se escriben con el Save del editor, y su Cancel los descarta.</summary>
    Private Sub ButtonMaskOccluded_Click(sender As Object, e As EventArgs) Handles ButtonMaskOccluded.Click
        If IsNothing(Selected_Slider) Then Exit Sub
        If Selected_Slider.Shapes.Count < 2 Then
            MsgBox("The project needs at least two shapes: one to cover the other.", vbInformation, "Layers and Occlusion")
            Exit Sub
        End If
        If ButtonMatSave.Enabled Then
            MsgBox("Save or cancel the material changes first.", vbInformation, "Layers and Occlusion")
            Exit Sub
        End If
        ' The result goes by shape name, to sliders the tool creates.
        For Each s In Selected_Slider.Shapes.ToList()
            If Not PuedeRecibirDatos(s, creaSliders:=True) Then Exit Sub
        Next
        Using frm As New Layering_Form(Selected_Slider, Selected_Shape?.Target, Selected_Preset, Selected_size, EditPreviewControl.Model.RecalculateNormals)
            If frm.ShowDialog(Me) = DialogResult.OK Then
                Dim aplicado = False
                Dim msn = Selected_Slider.Shapes.Select(Function(s) (Estaba:=_msnAlAbrir.ContainsKey(s), Valor:=_msnAlAbrir.GetValueOrDefault(s))).ToList()
                Try
                    frm.AplicarEn(Selected_Slider)
                    aplicado = True
                Catch ex As Exception
                    Logger.LogLazy(Function() "[LAYERING] apply: " & ex.ToString())
                    Try
                        If TypeOf ex Is LayeringSession.ProyectoSinRestaurarException Then Throw ex
                        ' El proyecto volvio a como estaba, con sus formas releidas (otros objetos, en el mismo lugar): se vuelve a tomar la elegida, con su material.
                        _msnAlAbrir = Selected_Slider.Shapes.Select(Function(s, i) (Forma:=s, Suyo:=msn(i))).Where(Function(x) x.Suyo.Estaba).ToDictionary(Function(x) x.Forma, Function(x) x.Suyo.Valor)
                        ComboBoxShapes_SelectedIndexChanged(ComboBoxShapes, EventArgs.Empty)
                        MsgBox("The result could not be applied: " & ex.Message & vbCrLf & "The project is as it was.", vbCritical, "Layers and Occlusion")
                    Catch otra As Exception
                        Logger.LogLazy(Function() "[LAYERING] reading the project again: " & otra.ToString())
                        DescartaYCierra("The result could not be applied: " & ex.Message, "Layers and Occlusion")
                        Exit Sub
                    End Try
                End Try
                If aplicado Then
                    Iniciado_Edit()
                    ' El resultado vale para el preset con que se calculo: si no es el que esta puesto aca, se pone.
                    If frm.OtroPreset IsNot Nothing AndAlso frm.OtroPreset <> CStr(ComboBoxPresets.SelectedItem) Then
                        ComboBoxPresets.SeleccionarExactoOPrimero(frm.OtroPreset)
                    ElseIf frm.OtroPreset IsNot Nothing Then
                        Actualiza_Preset()
                    Else
                        PonEnElPresetDeTrabajo(LayeringSession.Nombres)
                    End If
                End If
            End If
        End Using
        _LastBonesSignature = ""
        _LastSliderLayoutSignature = ""
        Lee_Zaps()
        Habilita_Zap_Buttons()
        Pone_SLiders()
        Lee_Bones()
        ' Tambien al cancelar: la otra ventana uso el mismo esqueleto, sin la pose del editor.
        Process_render_Changes(True)
    End Sub

    ''' <summary>Pone sliders del proyecto en el preset de trabajo con su valor por defecto, sin tocar los demas: Actualiza_Preset lo re-siembra
    ''' entero y descarta los valores sin guardar.</summary>
    Private Sub PonEnElPresetDeTrabajo(nombres As IEnumerable(Of String))
        For Each nombre In nombres
            Selected_Preset.Sliders.RemoveAll(Function(x) x.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase))
            Dim slid = Selected_Slider.SliderConNombre(nombre)
            If slid Is Nothing Then Continue For
            For Each sz In {WM_Config.SliderSize.Default, WM_Config.SliderSize.Big, WM_Config.SliderSize.Small}
                Selected_Preset.Sliders.Add(New PresetSlider_Class With {.Name = slid.Nombre, .DisplayName = slid.Nombre,
                                                                        .Value = slid.Default_Setting(sz), .Category = nif_cat, .Size = sz})
            Next
        Next
    End Sub

    Private Sub ButtonConform_Click(sender As Object, e As EventArgs) Handles ButtonConform.Click
        If IsNothing(Selected_Shape) OrElse IsNothing(Selected_Slider) Then Exit Sub
        If Selected_Slider.Shapes.Count < 2 Then
            MsgBox("The project needs at least two shapes to conform (source + target).", vbInformation, "Conform Sliders")
            Exit Sub
        End If
        If Not PuedeRecibirDatos(Selected_Shape) Then Exit Sub
        Using frm As New Conform_Form(Selected_Slider, Selected_Shape)
            AddHandler frm.Apply_Conformed, AddressOf ApplyConform
            frm.ShowDialog(Me)
            RemoveHandler frm.Apply_Conformed, AddressOf ApplyConform
        End Using
    End Sub
    Private Sub ApplyConform(frm As Conform_Form)
        ' El conform MUTA la shape, así que es una edición como cualquier otra: sin esta marca el editor
        ' se cerraba sin preguntar y el trabajo se perdía. Es la misma función que llaman los otros 30
        ' sitios que mutan algo (`Iniciado_Edit`, :44-48: pone `_Editando` y levanta `Edit_Begun`).
        Iniciado_Edit()
        Process_render_Changes(True)
    End Sub
End Class

