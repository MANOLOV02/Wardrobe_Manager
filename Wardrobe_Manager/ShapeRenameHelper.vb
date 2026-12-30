Imports System.Xml
Imports NiflySharp

''' <summary>
''' Rename de una shape del proyecto: todo lo que la nombra por texto. Canon: <c>OutfitProject::RenameShape</c>
''' (OutfitProject.cpp:5713-5783), sin sus dos defectos (datos externos que quedan apuntando al nombre viejo, y alias
''' borrados por PREFIJO en <c>Automorph::RenameShape</c>), y además con lo que la app ya mantiene y OS no: secuencias y
''' palette del NIF y el XML de HDT-SMP.
''' <para>DOS CAPAS, cada una con un solo dueño:</para>
''' <list type="bullet">
''' <item><see cref="RenombrarIdentidad"/>: NIF (+ animación + palette), &lt;Shape&gt;, XML de SMP,
''' &lt;ReferenceInfo ShapeName&gt; y cachés. La usan el botón Rename y Merge (que conserva su propia ley de datos).</item>
''' <item>Datos (<see cref="PlanearDatos"/> / <see cref="AplicarDatos"/>): la ley de nombres de OS para cada &lt;Data&gt;
''' y la copia a local de los externos. Solo el botón Rename.</item>
''' </list>
''' <para>CON DOS SHAPES DEL MISMO NOMBRE, lo que va por nombre es de la primera: sus &lt;Data&gt;
''' (<see cref="Slider_Data_class.RelatedShape"/>), el XML de SMP y ReferenceInfo (<see cref="SliderSet_Class.EsLaPrimeraDeSuNombre"/>). Renombrar
''' otra no los toca. <see cref="OfrecerRenombre"/> da un nombre propio a una segunda antes de escribirle datos de slider, y
''' <see cref="NombrarAlCrear"/> a todas al crear un proyecto.</para>
''' </summary>
Public NotInheritable Class ShapeRenameHelper

    Private Sub New()
    End Sub

    ''' <summary>⛔ SEDE ÚNICA de "¿sirve este nombre para una shape nueva o renombrada?" (Rename y Clone).
    ''' <list type="bullet">
    ''' <item>No vacío y sin espacios alrededor (los llamadores recortan, como OS no: la app lo hace en Clone).</item>
    ''' <item>Único en el proyecto (nombre o target, OrdinalIgnoreCase: así resuelven las cachés de la app) y en el NIF
    ''' (que puede traer shapes que el .osp no lista; OS valida contra workNif.GetShapeNames, OutfitProject.cpp:2477-2483).
    ''' <paramref name="propia"/> se excluye: un rename que solo cambia mayúsculas es válido.</item>
    ''' <item>Representable en Latin-1: el NIF escribe sus strings en Latin-1 (NiString.cs) y el .osp en UTF-8; un char
    ''' fuera de Latin-1 deja el NIF con '?' y el .osp con el real, y el proyecto deja de abrir (la carga exige que toda
    ''' &lt;Shape&gt; resuelva contra el NIF).</item>
    ''' <item>Sin '\' ni '/': son los separadores del texto de un &lt;Data&gt; (archivo.osd\bloque; BodySlide corta en el
    ''' último '/' o '\', SliderSet.cpp:354-362).</item>
    ''' <item>≤ 255 bytes Latin-1 (nombre de shape en el .tri, TriFileParser) y, por cada slider con datos de
    ''' <paramref name="formaDeDatos"/>, nombre de bloque <c>nombre_ + slider</c> ≤ 255 bytes UTF-8 (formato .osd).</item>
    ''' </list></summary>
    ''' <returns>El motivo (inglés, para el usuario) o Nothing si el nombre sirve.</returns>
    Public Shared Function MotivoNombreInvalido(ss As SliderSet_Class, nombre As String,
                                                Optional propia As Shape_class = Nothing,
                                                Optional formaDeDatos As Shape_class = Nothing) As String
        If String.IsNullOrWhiteSpace(nombre) Then Return "The name cannot be empty."
        If Not String.Equals(nombre, nombre.Trim(), StringComparison.Ordinal) Then Return "The name cannot start or end with spaces."
        If nombre.IndexOfAny({"\"c, "/"c}) >= 0 Then Return "The name cannot contain '\' or '/'."
        Dim latin1 = Text.Encoding.Latin1
        If Not String.Equals(latin1.GetString(latin1.GetBytes(nombre)), nombre, StringComparison.Ordinal) Then
            Return "The name can only use Latin-1 characters (NIF files store shape names in that encoding)."
        End If
        If latin1.GetByteCount(nombre) > 255 Then Return "The name is longer than 255 characters (limit of the .tri format)."
        ' The project's one law of a shape name in use (SliderSet_Class.ShapeNameInProject / ShapeNameInNif, ola 7g): a set-aside
        ' shape (UntakenShapes) is a project shape too.
        If ss.ShapeNameInProject(nombre, propia) Then
            Return $"A shape named '{nombre}' already exists in the project."
        End If
        If ss.ShapeNameInNif(nombre, propia) Then
            Return $"A shape named '{nombre}' already exists in the mesh."
        End If
        If formaDeDatos IsNot Nothing Then
            Dim prefijo = nombre.Replace(":", "_")
            For Each sl In ss.Sliders
                If Not sl.Datas.Any(Function(d) d.RelatedShape Is formaDeDatos) Then Continue For
                If Text.Encoding.UTF8.GetByteCount(prefijo & sl.Nombre) > 255 Then
                    Return $"The morph data name for slider '{sl.Nombre}' would exceed 255 bytes (limit of the .osd format)."
                End If
            Next
        End If
        Return Nothing
    End Function

    ''' <summary>Un &lt;Data&gt; de la shape y lo que se le hace, decidido ANTES de mutar nada.</summary>
    Friend NotInheritable Class DatoPlaneado
        Public Dato As Slider_Data_class
        Public NombreNuevo As String
        ''' <summary>Local con bloques EXCLUSIVOS: sus bloques (objetos capturados antes de mutar; se renombran).</summary>
        Public BloquesLocales As List(Of OSD_Block_Class)
        ''' <summary>Externo, o local con algún bloque que también nombra OTRO &lt;Data&gt; local: la foto de los diffs de
        ''' cada bloque. Se crean bloques locales NUEVOS con el nombre nuevo; los originales quedan para su otro dueño.</summary>
        Public DiffsACopiar As List(Of List(Of OSD_DataDiff_Class))
        Public EraExterno As Boolean
    End Class

    ''' <summary>Nombre nuevo de un dato, ley de OS (SliderData.h:73-82) en su orden: (i) es prefijo+slider ⇒
    ''' nuevo_+slider; (ii) empieza con el prefijo ⇒ nuevo_+resto; (iii) termina con el slider ⇒ nuevo_+slider; (iv) si
    ''' no, se conserva. Prefijo viejo en sus dos variantes (crudo y con ':'→'_', la convención de la app al crear
    ''' bloques); nuevo_ = nuevo con ':'→'_' (decisión del usuario 3-oct-2026). Comparación Ordinal, la de OS.</summary>
    Public Shared Function NombreDeDatoNuevo(nombreViejo As String, targetViejo As String, nuevo As String, slider As String) As String
        Dim nuevoSub = nuevo.Replace(":", "_")
        Dim prefijos = {targetViejo, targetViejo.Replace(":", "_")}.Distinct(StringComparer.Ordinal).ToList()
        For Each p In prefijos
            If String.Equals(nombreViejo, p & slider, StringComparison.Ordinal) Then Return nuevoSub & slider
        Next
        For Each p In prefijos
            If nombreViejo.StartsWith(p, StringComparison.Ordinal) Then Return nuevoSub & nombreViejo.Substring(p.Length)
        Next
        If nombreViejo.EndsWith(slider, StringComparison.Ordinal) Then Return nuevoSub & slider
        Return nombreViejo
    End Function

    ''' <summary>El plan de datos: cada &lt;Data&gt; de la shape (<see cref="Slider_Data_class.RelatedShape"/>, como resuelve la
    ''' app; nunca por prefijo — defecto de Automorph::RenameShape), con sus bloques capturados como OBJETOS antes de
    ''' cualquier mutación (las cachés resuelven por nombre y se invalidan al final). Lanza, sin haber mutado nada:
    ''' <list type="bullet">
    ''' <item>si un dato EXTERNO no tiene bloques legibles (decisión del usuario 3-oct-2026: se niega el rename; no hay
    ''' datos que copiar al local);</item>
    ''' <item>si un nombre nuevo pasa de 255 bytes UTF-8 (formato .osd; la rama (ii) puede alargar el nombre);</item>
    ''' <item>si un nombre nuevo choca con un bloque local o un &lt;Data&gt; que no es de este plan (MergeBlocksByName
    ''' sumaría los diffs al guardar; la carga rechazaría "Duplicated Slider Data").</item>
    ''' </list>
    ''' Un bloque local que también nombra OTRO &lt;Data&gt; local (estado que dejaba el defecto ya corregido de
    ''' MaterializeEditableLocalBlocks) no se renombra: este dato recibe su copia.</summary>
    Friend Shared Function PlanearDatos(shape As Shape_class, ss As SliderSet_Class, nuevo As String) As List(Of DatoPlaneado)
        Dim targetViejo = shape.Target
        Dim plan As New List(Of DatoPlaneado)
        For Each sl In ss.Sliders
            For Each d In sl.Datas
                If d.RelatedShape IsNot shape Then Continue For
                plan.Add(New DatoPlaneado With {.Dato = d, .NombreNuevo = NombreDeDatoNuevo(d.Nombre, targetViejo, nuevo, sl.Nombre)})
            Next
        Next
        Dim delPlan As New HashSet(Of Slider_Data_class)(plan.Select(Function(x) x.Dato), System.Collections.Generic.ReferenceEqualityComparer.Instance)
        ' Nombres que resuelven <Data> locales que NO son de este plan (la resolución es por nombre, sin mayúsculas).
        Dim nombresAjenos As New HashSet(Of String)(
            ss.Sliders.SelectMany(Function(sl) sl.Datas).Where(Function(d) d.Islocal AndAlso Not delPlan.Contains(d)).Select(Function(d) d.Nombre),
            StringComparer.OrdinalIgnoreCase)

        For Each p In plan
            Dim d = p.Dato
            If d.Islocal Then
                Dim bloques = d.RelatedLocalOSDBlocks.ToList()
                If bloques.Any(Function(b) nombresAjenos.Contains(b.BlockName)) Then
                    p.DiffsACopiar = bloques.Select(Function(b) b.SnapshotDiffs()).ToList()
                Else
                    p.BloquesLocales = bloques
                End If
            Else
                Dim ext = d.RelatedExternalOSDBlocks.ToList()
                If ext.Count = 0 Then
                    Throw New InvalidOperationException($"The morph data '{d.Nombre}' of slider '{d.ParentSlider.Nombre}' comes from an external file that could not be read, so it cannot be copied under the new name.")
                End If
                p.DiffsACopiar = ext.Select(Function(b) b.SnapshotDiffs()).ToList()
                p.EraExterno = True
            End If
            If Text.Encoding.UTF8.GetByteCount(p.NombreNuevo) > 255 Then
                Throw New InvalidOperationException($"The morph data name '{p.NombreNuevo}' would exceed 255 bytes (limit of the .osd format).")
            End If
        Next

        Dim bloquesDelPlan As New HashSet(Of OSD_Block_Class)(plan.Where(Function(x) x.BloquesLocales IsNot Nothing).SelectMany(Function(x) x.BloquesLocales),
                                                             System.Collections.Generic.ReferenceEqualityComparer.Instance)
        ' Un nombre por dato (un dato con varios bloques homónimos los conserva homónimos: es la suma que ya hace hoy la
        ' lectura por nombre).
        For Each g In plan.GroupBy(Function(x) x.NombreNuevo, StringComparer.OrdinalIgnoreCase)
            If g.Count() > 1 Then Throw New InvalidOperationException($"Two morph data entries would both be named '{g.Key}'.")
            If ss.OSDContent_Local.Blocks.Any(Function(b) Not bloquesDelPlan.Contains(b) AndAlso b.BlockName.Equals(g.Key, StringComparison.OrdinalIgnoreCase)) Then
                Throw New InvalidOperationException($"The project already has morph data named '{g.Key}'.")
            End If
        Next
        ' Clave de la carga: name + slider (OSP_Clases Load_and_Check_Shapedata, "Duplicated Slider Data").
        Dim claves As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each sl In ss.Sliders
            For Each d In sl.Datas
                If Not delPlan.Contains(d) Then claves.Add(d.Nombre & "|" & sl.Nombre)
            Next
        Next
        For Each p In plan
            If Not claves.Add(p.NombreNuevo & "|" & p.Dato.ParentSlider.Nombre) Then
                Throw New InvalidOperationException($"Slider '{p.Dato.ParentSlider.Nombre}' already has morph data named '{p.NombreNuevo}'.")
            End If
        Next
        Return plan
    End Function

    ''' <summary>Aplica el plan de datos. No lanza: todo lo que podía fallar se resolvió en <see cref="PlanearDatos"/>.
    ''' Bloques exclusivos: BlockName, name, texto y target cambian JUNTOS. Externos (decisión del usuario 3-oct-2026, la
    ''' ley de OS para la base —OutfitProject.cpp:5775— para toda shape) y bloques compartidos con otro dato: bloques
    ''' locales NUEVOS con el nombre nuevo desde la foto, y el dato queda local.</summary>
    ''' <returns>(datos renombrados, datos externos copiados a local, datos locales con bloque compartido copiados)</returns>
    Friend Shared Function AplicarDatos(ss As SliderSet_Class, plan As List(Of DatoPlaneado), nuevo As String) As (Datos As Integer, Externos As Integer, Compartidos As Integer)
        Dim externos = 0, compartidos = 0
        For Each p In plan
            Dim d = p.Dato
            If p.BloquesLocales IsNot Nothing Then
                For Each b In p.BloquesLocales
                    b.BlockName = p.NombreNuevo
                Next
            Else
                For Each diffs In p.DiffsACopiar
                    Dim b As New OSD_Block_Class(ss.OSDContent_Local) With {.BlockName = p.NombreNuevo}
                    b.DataDiff.AddRange(diffs)
                    b.RebuildCompactArrays()
                    ss.OSDContent_Local.Blocks.Add(b)
                Next
                If p.EraExterno Then
                    d.Islocal = True
                    d.TargetOsd = ss.LocalOsdFileName
                    externos += 1
                Else
                    compartidos += 1
                End If
            End If
            d.Nombre = p.NombreNuevo
            d.TargetSlider = p.NombreNuevo
            d.Target = nuevo
        Next
        Return (plan.Count, externos, compartidos)
    End Function

    ''' <summary>Resultado de <see cref="RenombrarIdentidad"/>.</summary>
    Public Structure ResultadoIdentidad
        Public BloquesAnimacion As Integer
        Public EntradasPalette As Integer
        Public SmpCambios As Integer
        ''' <summary>El proyecto tiene XML de SMP y no se pudo parsear: no se tocó (su física queda con el nombre viejo).</summary>
        Public SmpNoParseable As Boolean
        Public ReferenceInfo As Boolean
    End Structure

    ''' <summary>La identidad de la shape pasa a <paramref name="nuevo"/>. Precondición: el nombre ya lo validó el
    ''' llamador (cada uno en su dominio de unicidad). No lanza.</summary>
    Public Shared Function RenombrarIdentidad(shape As Shape_class, ss As SliderSet_Class, nuevo As String) As ResultadoIdentidad
        Dim r As New ResultadoIdentidad
        Dim nif = ss.NIFContent
        ' Con el nombre viejo, antes de cambiar nada: lo que apunta a la shape por nombre (SMP, ReferenceInfo) es de la primera que lo lleva.
        Dim esLaPrimera = ss.EsLaPrimeraDeSuNombre(shape)
        ' Todo lo que se resuelve por el nombre viejo, ANTES de cambiarlo (NifBlocksOf resuelve por Nombre): el bloque de una
        ' shape tomada o los de una apartada (ola 7g, r19k-04: el merge las lleva al resultado y las renombra si chocan).
        Dim nifShapes = ss.NifBlocksOf(shape)
#If DEBUG Then
        ' Ola 7g tester (WmMismaEscenaGate --ola7g, case 2): HEAD's rule - only a taken shape's block (RelatedNifShape); a set-aside
        ' shape's blocks keep their name.
        If WM_RenderExtensions.GateMutantOn("g7-rename-related-only") Then
            nifShapes = If(shape.RelatedNifShape Is Nothing, New List(Of INiShape), New List(Of INiShape) From {shape.RelatedNifShape})
        End If
#End If
        Dim viejoNif = nifShapes.FirstOrDefault()?.Name?.String
        Dim viejoNombre = shape.Nombre

        For Each nifShape In nifShapes
            Dim a = nif.RenombrarShapeConAnimacion(nifShape, nuevo)
            r.BloquesAnimacion += a.Bloques
            r.EntradasPalette += a.Palette
        Next

        ' Lo que la herramienta de capas recuerda de esta forma (sus pesos de antes, su lugar en el orden) la sigue.
        Dim viejoTarget = shape.Target, pesosDeAntes As LayeringSession.PesosCopiados = Nothing, papel As LayeringSession.Papel = Nothing
        If ss.LayeringPesosOriginales.Remove(viejoTarget, pesosDeAntes) Then ss.LayeringPesosOriginales(nuevo) = pesosDeAntes
        If ss.LayeringPapeles.Remove(viejoTarget, papel) Then ss.LayeringPapeles(nuevo) = papel

        shape.Nombre = nuevo
        shape.Target = nuevo

        ' HDT-SMP liga la física por el nombre de la shape del NIF.
        If esLaPrimera AndAlso Not String.IsNullOrEmpty(ss.PhysicsXmlContent) Then
            Dim smp = SmpPhysicsXml.RenombrarShape(ss.PhysicsXmlContent, If(viejoNif, viejoNombre), nuevo)
            If smp.Parseo Then
                ss.PhysicsXmlContent = smp.Xml
                r.SmpCambios = smp.Cambios
            Else
                r.SmpNoParseable = True
            End If
        End If

        ' <ReferenceInfo ShapeName>: OS lo reescribe con el nombre de la base salvo que el set referencie OTRO proyecto
        ' (ProjectFile + ProjectName + ShapeName, OutfitProject.cpp:461-466). Decisión del usuario 3-oct-2026.
        Dim refInfo = TryCast(ss.Nodo.SelectSingleNode("ReferenceInfo"), XmlElement)
        If esLaPrimera AndAlso refInfo IsNot Nothing AndAlso
           Not (refInfo.GetAttribute("ProjectFile").Length > 0 AndAlso refInfo.GetAttribute("ProjectName").Length > 0) AndAlso
           String.Equals(refInfo.GetAttribute("ShapeName"), viejoNombre, StringComparison.Ordinal) Then
            refInfo.SetAttribute("ShapeName", nuevo)
            r.ReferenceInfo = True
        End If

        ss.InvalidateAllLookupCaches()
        Return r
    End Function

    ''' <summary>Resultado del rename completo (para la UI y los gates).</summary>
    Public Structure ResultadoRename
        Public Identidad As ResultadoIdentidad
        Public Datos As Integer
        Public ExternosCopiados As Integer
        Public CompartidosCopiados As Integer
    End Structure

    ''' <summary>El plan completo del botón, sin mutar: validación del nombre (la de los nombres de datos la hace el plan
    ''' sobre los que de verdad produce), plan de datos y, si el rename lo va a tocar (la shape es la primera de su nombre), XML de SMP parseable.</summary>
    Private Shared Function Planear(shape As Shape_class, ss As SliderSet_Class, nuevo As String) As List(Of DatoPlaneado)
        Dim motivo = MotivoNombreInvalido(ss, nuevo, shape)
        If motivo IsNot Nothing Then Throw New InvalidOperationException(motivo)
        Dim plan = PlanearDatos(shape, ss, nuevo)
        If ss.EsLaPrimeraDeSuNombre(shape) AndAlso Not String.IsNullOrEmpty(ss.PhysicsXmlContent) Then
            Dim prueba = SmpPhysicsXml.RenombrarShape(ss.PhysicsXmlContent, If(shape.RelatedNifShape?.Name?.String, shape.Nombre), nuevo)
            If Not prueba.Parseo Then
                Throw New InvalidOperationException("The project's physics XML cannot be parsed, so its reference to this shape cannot be renamed.")
            End If
        End If
        Return plan
    End Function

    ''' <summary>Por qué no se puede renombrar (para la UI, antes de confirmar), o Nothing. Es el MISMO plan que
    ''' <see cref="Renombrar"/>: el diálogo no puede prometer otra cosa.</summary>
    Public Shared Function MotivoParaNoRenombrar(shape As Shape_class, ss As SliderSet_Class, nuevo As String) As String
        Try
            Planear(shape, ss, nuevo)
            Return Nothing
        Catch ex As InvalidOperationException
            Return ex.Message
        End Try
    End Function

    ''' <summary>Rename completo (botón). Plan primero; si algo no cierra, lanza SIN haber tocado nada. Después datos e
    ''' identidad.</summary>
    Public Shared Function Renombrar(shape As Shape_class, ss As SliderSet_Class, nuevo As String) As ResultadoRename
        Dim plan = Planear(shape, ss, nuevo)
        Dim d = AplicarDatos(ss, plan, nuevo)
        Dim id = RenombrarIdentidad(shape, ss, nuevo)
        Return New ResultadoRename With {.Identidad = id, .Datos = d.Datos, .ExternosCopiados = d.Externos, .CompartidosCopiados = d.Compartidos}
    End Function

    ''' <summary>Los nombres que no puede tomar una shape de <paramref name="ss"/> que comparte el suyo, en una pasada: los del proyecto y los de las
    ''' shapes del NIF (<see cref="SliderSet_Class.ShapeNamesInUse"/>), y los de los nodos, porque el motor busca un objeto por nombre entre
    ''' nodos y shapes (GetObjectByName, FO4 0x1416BEEB0).</summary>
    Private Shared Function NombresEnUso(ss As SliderSet_Class) As HashSet(Of String)
        Dim r As New HashSet(Of String)(ss.ShapeNamesInUse(), StringComparer.OrdinalIgnoreCase)
        For Each n In ss.NIFContent.Blocks.OfType(Of NiflySharp.Blocks.NiNode)()
            If n.Name?.String IsNot Nothing Then r.Add(n.Name.String)
        Next
        Return r
    End Function

    ''' <summary>⛔ SEDE ÚNICA de lo que hacen zap, Conform, Merge y la herramienta de capas antes de escribir datos de slider en una shape de un proyecto que trae nombres
    ''' repetidos: el .osp y el .osd los guardan por nombre, y ese nombre es de la primera (<see cref="Shape_class.SusDatosPorNombre"/>). Si
    ''' <paramref name="shape"/> no es la primera y el proyecto tiene algún slider o zap, ofrece renombrarla; si no es posible, dice el motivo.</summary>
    ''' <param name="creaSliders">El gesto crea los sliders que escribe (la herramienta de capas): se ofrece aunque el proyecto no tenga ninguno.</param>
    ''' <returns>Sigue: el gesto puede seguir. Renombrada: aceptado y hecho (el llamador actualiza su lista y marca la edición).</returns>
    Public Shared Function OfrecerRenombre(shape As Shape_class, ss As SliderSet_Class, Optional creaSliders As Boolean = False) As (Sigue As Boolean, Renombrada As Boolean)
        If shape.SusDatosPorNombre OrElse (ss.Sliders.Count = 0 AndAlso Not creaSliders) Then Return (True, False)
        Dim enUso = NombresEnUso(ss)
        Dim nuevo = SliderSet_Class.PrimerNombreLibre(shape.Nombre, 1, Function(n) Not enUso.Contains(n))
        Dim motivo = MotivoParaNoRenombrar(shape, ss, nuevo)
        If motivo IsNot Nothing Then
            MsgBox(motivo, vbOKOnly + vbExclamation, "Rename shape")
            Return (False, False)
        End If
        If MsgBox($"Another shape named '{shape.Nombre}' comes first in this project, and slider data is stored by shape name. Rename this shape to '{nuevo}' and continue?" & vbCrLf &
                  "Changes stay in memory until you save.", vbYesNo + vbQuestion, "Rename shape") <> vbYes Then Return (False, False)
        Renombrar(shape, ss, nuevo)
        Return (True, True)
    End Function

    ''' <summary>Create from NIF, sobre el NIF recién leído y antes de convertirlo y de crear las filas del proyecto (el .osp, el .osd y el .tri
    ''' identifican una shape por nombre): cada shape que toma el cargador (<see cref="Nifcontent_Class_Manolo.TakesShape"/>) queda con un nombre
    ''' propio. En cada grupo del mismo nombre la primera lo conserva y las demás toman nombre_1, nombre_2…; las que no tienen nombre,
    ''' Shape_0, Shape_1… (la convención de SceneNifExporter): el primero que no esté en uso (<see cref="NombresEnUso"/>) ni sea una clave del .tri, que le
    ''' daría morphs que no son suyos.
    ''' <para>Va antes de Optimize porque la conversión de LE llama a RenameDuplicateShapes de NiflySharp, que no sabe de secuencias ni de .tri.</para></summary>
    ''' <returns>Por nombre repetido, los nombres con que quedaron sus shapes, en orden de bloque. Vacío si no había repetidas.</returns>
    Public Shared Function NombrarAlCrear(ss As SliderSet_Class, clavesDelTri As IEnumerable(Of String)) As Dictionary(Of String, List(Of String))
        Dim nif = ss.NIFContent
        Dim enUso = NombresEnUso(ss)
        enUso.UnionWith(clavesDelTri)
        Dim libre = Function(n As String) enUso.Add(n)      ' el que toma una shape queda en uso para las que siguen
        Dim tomadas = nif.NifShapes.Where(Function(s) s IsNot Nothing AndAlso nif.TakesShape(s)).ToList()
        Dim repetidas As New Dictionary(Of String, List(Of String))(StringComparer.OrdinalIgnoreCase)
        For Each grupo In tomadas.GroupBy(Function(s) If(s.Name?.String, ""), StringComparer.OrdinalIgnoreCase)
            Dim indice = If(grupo.Key = "", 0, 1)
            If grupo.Key = "" Then
                For Each s In grupo
                    nif.RenombrarShapeConAnimacion(s, SliderSet_Class.PrimerNombreLibre("Shape", indice, libre))
                Next
            ElseIf grupo.Count() > 1 Then
                For Each s In grupo.Skip(1)
                    nif.RenombrarShapeConAnimacion(s, SliderSet_Class.PrimerNombreLibre(s.Name.String, indice, libre))
                Next
                repetidas.Add(grupo.Key, grupo.Select(Function(s) s.Name.String).ToList())
            End If
        Next
        Return repetidas
    End Function

End Class
