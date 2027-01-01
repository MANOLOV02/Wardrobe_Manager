' Version Uploaded of Wardrobe 3.2.0
Imports System.ComponentModel
Imports System.IO
Imports System.Net
Imports System.Xml
Imports K4os.Hash.xxHash
Imports NiflySharp
Imports NiflySharp.Blocks

Public Class Create_from_Nif_Form
    Private WithEvents EditPreviewControl As PreviewControl = Nothing
    Private _initializingUI As Boolean = False
    Private Selected_OSP As New OSP_Project_Class
    Private selected_slider As New SliderSet_Class(Selected_OSP)
    Private HasSaved As Boolean = False
    ''' <summary>Fallout 4's precombined meshes: the .csg read so far (PrecombinedLaw), one for the program.</summary>
    Private Shared ReadOnly _precombinados As New PrecombinedStore()

    Sub New()

        ' Esta llamada es exigida por el diseñador.
        InitializeComponent()
        'ThemeManager.SetTheme(Config_App.Current.theme, Me)
        ' Agregue cualquier inicialización después de la llamada a InitializeComponent().

    End Sub
    Public Sub New(keys As List(Of String), rootPrefix As String, allowedExts As HashSet(Of String), initialkey As String)
        InitializeComponent()
        ArgumentNullException.ThrowIfNull(keys)
        ArgumentNullException.ThrowIfNull(allowedExts)
        Me.DictionaryPicker_Control1.Initialize(keys, rootPrefix, allowedExts)
        Me.DictionaryPicker_Control1.Preselect(initialkey)
        Me.DictionaryPicker_Control1.AllowClone = True
        Me.DictionaryPicker_Control1.btnOk.Text = "Create"
        Me.DictionaryPicker_Control1.btnOk.Font = New Font(Me.DictionaryPicker_Control1.btnOk.Font, FontStyle.Bold)
        Me.DictionaryPicker_Control1.btnCancel.Text = "Exit"
    End Sub


    Private Sub Create_from_Nif_2_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        ' El checkbox refleja el ajuste persistido; el flag evita que este seteo dispare el handler
        ' (que reescribiria el config y forzaria un re-read del nif antes de haber seleccionado nada).
        _initializingUI = True
        chkAutoConvert.Checked = WM_Config.Current.Setting_AutoConvertNif
        _initializingUI = False
        ' Solo aplica al camino LE -> SE; en Fallout 4 no hay conversion automatica que ofrecer.
        chkAutoConvert.Enabled = (Config_App.Current.Game = Config_App.Game_Enum.Skyrim)

        EditPreviewControl = New PreviewControl With {.Dock = DockStyle.Fill}
        EditPreviewControl.Intent.DrawEngineSkippedForEditing = True   ' the NIF being imported: a piece view (C2 v3 L5)
        Panel1.Controls.Add(EditPreviewControl)
        EditPreviewControl.Model.SingleBoneSkinning = False
        EditPreviewControl.Model.RecalculateNormals = False
        EditPreviewControl.AllowMask = False
    End Sub

    Private Sub DictionaryPicker_Control1_OkClicked() Handles DictionaryPicker_Control1.OkClicked
        ' The project of a precombined mesh, until its .osp is written: what fails before takes its new materials away
        Dim comun As PrecombinedProject = Nothing
        Try
            If IsNothing(selected_slider) Then Exit Sub
            If selected_slider.Unreadable_NIF Then Throw New Exception("Unreadable NIF")
            If selected_slider.Unreadable_Project Then Throw New Exception("Unreadable Project")
            ' Ola 7e (p7e-09): no shape the app can use - nothing is written and the user is told why (an informed refusal, not an
            ' error: no Throw through the generic "Error creating project" box and its stack trace).
            Dim sinFormas = NoUsableShapesNotice()
            If sinFormas IsNot Nothing Then
                MsgBox(sinFormas, vbExclamation, "No project created")
                Exit Sub
            End If
            ' ⛔ EL NOMBRE SE VALIDA ANTES DE ARMAR NINGUNA RUTA. Con el cuadro vacío, el segundo
            ' argumento de `Path.Combine` quedaba como "\nombre.nif", que Windows considera una ruta
            ' ENRAIZADA (`Path.IsPathRooted("\.nif")` = True), y `Combine` DESCARTA el primer argumento:
            ' la malla terminaba en "\.nif", o sea la raíz de la unidad, y el proyecto en
            ' "…\SliderSets.osp" — hermano de la carpeta, no adentro. Sin excepción y sin aviso: hasta
            ' creaba el directorio en la raíz. Con espacios tampoco fallaba: creaba una carpeta "  ".
            ' Mismo criterio que `Editor_Form.ButtonRenderScreenshot_Click`.
            Dim nombreProyecto As String = TextBox1.Text.Trim()
            If String.IsNullOrEmpty(nombreProyecto) Then Throw New Exception("Enter a project name.")
            If nombreProyecto.IndexOfAny(IO.Path.GetInvalidFileNameChars()) >= 0 Then
                Throw New Exception("The project name has characters that are not valid in a file name.")
            End If

            Dim OSPFIle = Path.Combine(Wardrobe_Manager_Form.Directorios.SliderSetsRoot, nombreProyecto) + ".osp"
            If IO.File.Exists(OSPFIle) Then Throw New Exception("OSP File already exist")
            Dim New_Nif = Path.Combine(Wardrobe_Manager_Form.Directorios.ShapedataRoot, nombreProyecto, nombreProyecto + ".nif")
            Dim New_osd = Path.Combine(Wardrobe_Manager_Form.Directorios.ShapedataRoot, nombreProyecto, nombreProyecto + ".osd")

            ' A precombined mesh of Fallout 4: a common mesh is made on a copy, and what is seen is not touched. Its materials are asked for before anything is written
            If selected_slider.NIFContent.PrecombinedView Then
                comun = New PrecombinedProject(selected_slider.NIFContent, nombreProyecto)
                Dim reparo = comun.Refusal(Wardrobe_Manager_Form.Directorios.Fallout4data)
                If reparo IsNot Nothing Then
                    MsgBox(reparo, vbExclamation, "No project created")      ' the user can change it: said as NoUsableShapesNotice's, not as an error
                    Exit Sub
                End If
            End If

            If Directory.Exists(Path.GetDirectoryName(New_Nif)) = False Then
                Directory.CreateDirectory(Path.GetDirectoryName(New_Nif))
            End If

            For Each sli In selected_slider.Sliders
                For Each da In sli.Datas
                    da.TargetOsd = IO.Path.GetFileName(New_osd)
                Next
            Next
            ' SSE: sincronizar el link in-NIF de física HDT-SMP con el sidecar del proyecto nuevo y escribir
            ' el sidecar (mismo modelo que Save_Shapedatas / HH_OFFSET-.hht). El path se ajusta ANTES de guardar.
            Dim smpXmlPath As String = Nothing
            If Config_App.Current.Game = Config_App.Game_Enum.Skyrim AndAlso Not String.IsNullOrEmpty(selected_slider.PhysicsXmlContent) Then
                smpXmlPath = Path.ChangeExtension(New_Nif, ".xml")
                selected_slider.NIFContent.SetSmpPhysicsXmlPath(SliderSet_Class.BuildSmpInNifPath(smpXmlPath))
            End If
            ' ⛔⛔ LA PREGUNTA DE REEMPLAZO VA ACÁ, ANTES DE ESCRIBIR NADA. `Save_As_Manolo_ConCopia` es
            ' un `Sub` y con "No" hace `Exit Sub` MUDO: no devuelve nada y no tira. Con la pregunta
            ' adentro, decir "No" no cortaba el flujo — se seguía escribiendo el .xml de física, el .osd
            ' y el .osp, y los tres quedaban describiendo un .nif VIEJO y AJENO, el que ya estaba en esa
            ' ruta. El guard de arriba sólo cubre el .osp; el .nif no estaba cubierto por nadie.
            ' Es el MISMO patrón que ya usa el .osd tres líneas más abajo (`If Not ... Save_As(...) Then
            ' Throw`): un solo punto de decisión, y el flujo no sigue sin él.
            ' ⛔ No se cambia la firma de `Save_As_Manolo_ConCopia`: vive en FO4_Base_Library y la
            ' consumen los dos proyectos — no se toca una librería compartida por esto.
            If IO.File.Exists(New_Nif) Then
                If MsgBox("NIF File already exists, replace?", vbYesNo, "Warning") = MsgBoxResult.No Then
                    Throw New Exception("The mesh was not replaced, project not created: " & New_Nif)
                End If
            End If
            ' Con copia: alta de un proyecto nuevo desde el editor, dato del usuario. `Overwrite:=True`
            ' porque la pregunta ya se hizo arriba — si quedara en False preguntaría DOS VECES.
            comun?.WriteMaterials(Wardrobe_Manager_Form.Directorios.Fallout4data)
            Dim mesh = If(comun?.Nif, selected_slider.NIFContent)
            mesh.Save_As_Manolo_ConCopia(New_Nif, True)
            If smpXmlPath IsNot Nothing Then
                ' ⛔ NO `File.WriteAllText`: CREATE_ALWAYS sobre un destino OCULTO da ACCESS_DENIED. Con
                ' copia, igual que el sidecar de física que escribe `Save_Shapedatas`: es dato del
                ' proyecto del usuario. conBom:=True = lo que emitía `WriteAllText(..., Encoding.UTF8)`.
                ' Ver Ba2_Bsa_Library\EscrituraEnElLugar.vb.
                EscribirTextoUtf8(smpXmlPath, selected_slider.PhysicsXmlContent, conCopia:=True, conBom:=True)
            End If
            ' ⛔ Si el .osd NO se escribió (el usuario dijo "No" al reemplazar uno preexistente), NO se
            ' puede grabar el .osp: sus <Data> ya nombran New_osd (arriba, línea del TargetOsd), así que
            ' el proyecto nuevo quedaría heredando en silencio los morphs del proyecto VIEJO que dejó
            ' ese archivo ahí. Queda un .nif huérfano en ShapeData (se escribió unas líneas más arriba);
            ' es mucho menos malo que un proyecto con morphs ajenos, y el usuario ve el error.
            If Not selected_slider.OSDContent_Local.Save_As(New_osd, False) Then
                Throw New Exception("The osd file was not written, project not created: " & New_osd)
            End If
            ' El nombre YA VALIDADO, no el crudo del cuadro: estos tres viajan al .osp y una carpeta de
            ' datos con espacios al borde o con caracteres inválidos no se resuelve después.
            selected_slider.Nombre = nombreProyecto
            selected_slider.DataFolderValue = nombreProyecto
            selected_slider.SourceFileValue = nombreProyecto + ".nif"
            Selected_OSP.Save_Pack_As(OSPFIle, False)
            Dim nuevos = If(comun Is Nothing, 0, comun.NewMaterials)
            comun = Nothing
            selected_slider.BypassDiskShapeDataLoad = False
            selected_slider.ShapeDataLoaded = False
            selected_slider.LastShapeDataSignature = ""
            selected_slider.Unreadable_NIF = False
            selected_slider.Unreadable_Project = False
            Me.HasSaved = True
            MsgBox("Project created" & If(nuevos = 0, "", $". New materials in Materials\{nombreProyecto}: {nuevos}"), vbInformation, "Success")

        Catch ex As Exception
            comun?.UndoMaterials()
            MsgBox("Error creating project:" + ex.ToString, vbCritical, "Error")
        End Try
    End Sub

    Private Sub DictionaryPicker_Control1_CancelClicked() Handles DictionaryPicker_Control1.CancelClicked
        Me.Close()

    End Sub

    Private Sub ChkDirSkeleton_CheckedChanged(sender As Object, e As EventArgs) Handles chkDirSkeleton.CheckedChanged
        If Last_key <> "" Then Read_selected(Last_key)
    End Sub

    Private Sub Create_from_Nif_2_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        ' Restore global skeleton
        SkeletonInstance.Default.LoadFromConfig(True, True)
        ' The one release of the preview (PreviewControl.Release, ola 7g round 2b).
        PreviewControl.Release(EditPreviewControl)
        If Me.HasSaved = True Then
            Me.DialogResult = DialogResult.Yes
        Else
            Me.DialogResult = DialogResult.No
        End If
    End Sub




    Private _dirSkeletonKey As String = Nothing
    Private _loadedSkeletonKey As String = Nothing

    ''' <summary>Reads <paramref name="key"/> into a new slider set and draws it; <paramref name="antesDeDibujar"/> (a gate's, LeerParaArnes; Nothing in the app) runs on
    ''' that slider set after its NIF is read and before the view's first render.</summary>
    Private Sub Read_selected(key As String, Optional antesDeDibujar As Action(Of SliderSet_Class) = Nothing, Optional bytes As Byte() = Nothing)
        Dim fil As String = key
        ' Ola 7g (p7e-11): hasta leer este NIF, "Create" no tiene veredicto: apagado (lo decide el final de este metodo).
        DictionaryPicker_Control1.HostAllowsOk = False
        selected_slider.ParentOSP.xml.DocumentElement.InnerText = ""
        selected_slider = New SliderSet_Class(selected_slider.ParentOSP) With {
            .BypassDiskShapeDataLoad = True
        }
        CheckBox1.Enabled = False          ' until the NIF is read: it says where its .tri is
        lblTriDeclarado.Visible = False

        ' Check for skeleton.nif in the same directory
        Dim dirPath = IO.Path.GetDirectoryName(fil)
        Dim skelKey = If(String.IsNullOrEmpty(dirPath), "skeleton.nif", dirPath & "\skeleton.nif")
        _dirSkeletonKey = If(FilesDictionary_class.Dictionary.ContainsKey(skelKey), skelKey, Nothing)
        chkDirSkeleton.Enabled = _dirSkeletonKey IsNot Nothing

        Try
            Dim TriFileParese As FO4_Base_Library.TriFile = Nothing

            Dim filLoc As FilesDictionary_class.File_Location = Nothing
            If bytes Is Nothing AndAlso Not FilesDictionary_class.Dictionary.TryGetValue(fil, filLoc) Then Return
            selected_slider.NIFContent.Load_Manolo(If(bytes, filLoc.GetBytes))
            Dim tri = TriDelNif(fil, selected_slider.NIFContent)
            CheckBox1.Enabled = tri.Hay
            If CheckBox1.Checked Then TriFileParese = tri.Leer()
            If tri.Falta IsNot Nothing Then
                lblTriDeclarado.Text = "Named .tri not usable: " & tri.Falta
                ToolTip1.SetToolTip(lblTriDeclarado, $"This NIF names its morphs file ({BodyTriLaw.Nombre}: {tri.Falta}) and that file is not in the game's data, or is not a BodySlide .tri: no sliders are imported.")
                lblTriDeclarado.Visible = True
            End If
            Dim repetidas = ShapeRenameHelper.NombrarAlCrear(selected_slider, If(TriFileParese?.ShapeMorphs.Keys, Enumerable.Empty(Of String)()))

            Dim OptResult As NifFileOptimizeResult = Nothing
            Dim ver = selected_slider.NIFContent.Header.Version

            If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then

                ' Solo soportado: Skyrim LE -> Skyrim SE. Con "Auto-convert" encendido no se pregunta:
                ' el prompt salia en CADA seleccion del picker, no una vez por sesion (MsgBox no tiene
                ' "Yes to all"), asi que la decision vive en el checkbox y se persiste en wm_config.json.
                If ver.IsSK Then
                    Dim doOptimize As Boolean = chkAutoConvert.Checked
                    If Not doOptimize Then
                        doOptimize = (MsgBox("Current nif is Skyrim LE. Try to optimize it to Skyrim SE?", MsgBoxStyle.Information Or MsgBoxStyle.YesNo, "Warning") = MsgBoxResult.Yes)
                    End If
                    If doOptimize Then
                        OptResult = selected_slider.NIFContent.Optimize(Config_App.Game_Enum.Skyrim)
                        If Not IsNothing(OptResult) AndAlso OptResult.VersionMismatch Then
                            MsgBox("Optimization failed, not supported for this file and game.", MsgBoxStyle.Critical, "Error")
                        End If
                    End If
                ElseIf Not ver.IsSSE Then
                    MsgBox("Current nif does not match Skyrim SE, and automatic optimization is only supported from Skyrim LE to Skyrim SE.", MsgBoxStyle.Critical, "Warning")
                End If

            ElseIf Config_App.Current.Game = Config_App.Game_Enum.Fallout4 Then
                If Not ver.IsFO4 Then
                    MsgBox("Current nif does not match Fallout 4, and automatic optimization to Fallout 4 is not supported.", MsgBoxStyle.Critical, "Warning")
                End If
                PrecombinedLaw.Fill(selected_slider.NIFContent, _precombinados)

            End If

            ' SSE: detectar física HDT-SMP desde el link in-NIF autoritativo (mismo resolver que la carga
            ' normal). Sin esto, HasPhysics queda en False aunque el NIF traiga SMP.
            If Config_App.Current.Game = Config_App.Game_Enum.Skyrim Then
                selected_slider.PhysicsXmlContent = SmpPhysicsXml.ResolverXmlDeFisica(selected_slider.NIFContent, Nothing, Wardrobe_Manager_Form.Directorios.Fallout4data)
            End If

            For Each shap In selected_slider.NIFContent.GetShapes

                ' Ola 7e (p7e-01): the loader's one law (TakesShape: a class it takes and a shader with a material), as the material
                ' dictionary and NifRenderableShape.FromNif read it - a water or sky shape has no material and is not taken.
                Dim toma = selected_slider.NIFContent.TakesShape(shap)
#If DEBUG Then
                ' Ola 7e tester (WmMismaEscenaGate --create-from-nif): HEAD's filter, the class alone (p7e-01 undone).
                If WM_RenderExtensions.GateMutantOn("cfn-supported-shape") Then toma = Nifcontent_Class_Manolo.SupportedShape(shap.GetType)
#End If
                If toma Then
                    Dim shapec As New Shape_class(shap.Name.String, selected_slider)
                    selected_slider.Shapes.Add(shapec)
                End If
            Next

            selected_slider.OSDContent_Local = New OSD_Class(selected_slider)

            If Not IsNothing(TriFileParese) Then
                Try
                    For Each shapeMorph In TriFileParese.ShapeMorphs
                        ' A name the NIF repeated: Fallout 4 gives the morph to the first shape of that name (f4ee, BodyMorphInterface.cpp:1372), which kept
                        ' it, so there the entry is read as any other. Skyrim gives it to every one (skee64, BodyMorphInterface.cpp:613-617) and drops it
                        ' whole on those whose vertices it does not fit in (m_maxIndex, :364/:405/:447).
                        Dim candidatas As List(Of (Nombre As String, Vertices As Integer)) = Nothing
                        Dim renombradas As List(Of String) = Nothing
                        If Config_App.Current.Game = Config_App.Game_Enum.Skyrim AndAlso repetidas.TryGetValue(shapeMorph.Key, renombradas) Then
                            candidatas = selected_slider.NIFContent.NifShapes.
                                Where(Function(s) renombradas.Contains(s.Name.String)).
                                Select(Function(s) (s.Name.String, ShapeGeometryFactory.[For](s, selected_slider.NIFContent).VertexCount)).ToList()
                        End If
                        For Each morp In shapeMorph.Value
                            Dim destinos = candidatas?.Where(Function(c) morp.MaxVertexIndex < c.Vertices).ToList()
                            If destinos IsNot Nothing AndAlso destinos.Count = 0 Then Continue For   ' it moves nothing in the game
                            Dim esUv As Boolean = (morp.MorphType = FO4_Base_Library.TriMorphType.UV)
                            Dim existente = selected_slider.SliderConNombre(morp.Name)
                            If existente Is Nothing Then
                                selected_slider.Sliders.Add(New Slider_class(morp.Name, selected_slider, morp.MorphType))
                                selected_slider.NotifySlidersChanged()
                            ElseIf existente.IsUV <> esUv Then
                                ' El .tri trae el MISMO nombre en las dos secciones (posicion Y uv). El motor de
                                ' SSE si soporta el par — BodyMorphMap es unordered_map<nombre, pair<pos, uv>>
                                ' (skee64 BodyMorphInterface.h) — pero el modelo del .osp NO: un slider es
                                ' posicion O uv (Slider_class.IsUV, y MorphingHelper.ResolveSlider devuelve UN
                                ' SliderKind), y dos sliders con el mismo nombre revientan MorphDiffs, que se
                                ' indexa por nombre (MorphingHelper.LoadMorphTargets: shape.MorphDiffs.Add).
                                ' Si el match fuera SOLO por nombre, la segunda entrada se colgaría del slider
                                ' de la PRIMERA y sus deltas se aplicarían con el tipo equivocado — deltas de UV
                                ' sumados a POSICIONES, que es justo lo que deforma la malla.
                                ' Se conserva la primera y se descarta la segunda, avisando: perder un canal es
                                ' recuperable, aplicarlo como el otro tipo no.
                                Logger.LogLazy(Function() $"[TRI2OSD] shape='{shapeMorph.Key}' morph='{morp.Name}': el .tri lo declara como posicion Y como uv; el modelo del .osp no admite las dos. Se conserva {If(existente.IsUV, "UV", "POSICION")} y se descarta {If(esUv, "UV", "POSICION")}.")
                                Continue For
                            End If
                            Dim slider = selected_slider.SliderConNombre(morp.Name)
                            If destinos IsNot Nothing Then
                                For Each destino In destinos
                                    ShapeDuplicacionNucleo.EscribirMorphsDelNuevo(selected_slider, slider, destino.Nombre,
                                        morp.Offsets.Select(Function(dif) New OSD_DataDiff_Class With {.Index = dif.Key, .X = dif.Value.X, .Y = dif.Value.Y, .Z = dif.Value.Z}).ToList())
                                Next
                                Continue For
                            End If
                            Dim dat As Slider_Data_class
                            Dim datnombre = shapeMorph.Key.Replace(":", "_") + slider.Nombre
                            If Not slider.Datas.Any(Function(pf) pf.Nombre.Equals(datnombre, StringComparison.OrdinalIgnoreCase)) Then
                                slider.Datas.Add(New Slider_Data_class(datnombre, slider, shapeMorph.Key, "Tochange.osd"))
                            End If
                            dat = slider.Datas.First(Function(pf) pf.Nombre.Equals(datnombre, StringComparison.OrdinalIgnoreCase))

                            Dim block = New OSD_Block_Class(selected_slider.OSDContent_Local) With {.BlockName = dat.Nombre, .ParentOSDContent = selected_slider.OSDContent_Local, .DataDiff = New List(Of OSD_DataDiff_Class)}
                            selected_slider.OSDContent_Local.Blocks.Add(block)
                            For Each dif In morp.Offsets
                                Dim newdd = New OSD_DataDiff_Class With {.Index = dif.Key, .X = dif.Value.X, .Y = dif.Value.Y, .Z = dif.Value.Z}
                                block.DataDiff.Add(newdd)
                            Next
                        Next
                    Next
                Catch ex As Exception
#If DEBUG Then
                    Debugger.Break()
#End If
                End Try
            End If

            selected_slider.Unreadable_NIF = False
            selected_slider.ShapeDataLoaded = True
            selected_slider.InvalidateShapeDataLookupCache()
            selected_slider.RebuildShapeDataLookupCache()

        Catch ex As Exception
#If DEBUG Then
            Debugger.Break()
#End If
            selected_slider.Unreadable_NIF = True
        End Try


        TextBox1.Text = IO.Path.GetFileNameWithoutExtension(fil)
        selected_slider.OutputPathValue = IO.Path.GetDirectoryName(fil)
        selected_slider.OutputFileValue = IO.Path.GetFileNameWithoutExtension(fil)
        selected_slider.SourceFileValue = fil
        ' Load skeleton only if it changed (avoid reloading for NIFs in the same directory)
        Dim targetSkelKey = If(chkDirSkeleton.Checked AndAlso _dirSkeletonKey IsNot Nothing, _dirSkeletonKey, "")
        If Not String.Equals(_loadedSkeletonKey, targetSkelKey, StringComparison.OrdinalIgnoreCase) Then
            If targetSkelKey <> "" Then
                SkeletonInstance.Default.LoadFromKey(targetSkelKey)
            Else
                SkeletonInstance.Default.LoadFromConfig(True, True)
            End If
            _loadedSkeletonKey = targetSkelKey
        End If

        ' Ola 7e (p7e-09): "Create" off when the NIF has no shape the app can use (the guard in OkClicked stays the authority). Ola 7g
        ' (p7e-11): the form's verdict, not the button - the picker combines it with its selection (DictionaryPicker_Control.HostAllowsOk).
        DictionaryPicker_Control1.HostAllowsOk = (NoUsableShapesNotice() Is Nothing)
        EditPreviewControl.WM_Set_Last_rendered(Nothing)
        EditPreviewControl.Model.FloorOffset = -selected_slider.HighHeelHeight
        antesDeDibujar?.Invoke(selected_slider)
        EditPreviewControl.Update_Render(selected_slider, True, Nothing, Nothing, WM_Config.SliderSize.Default)
    End Sub

    ''' <summary>The .tri the sliders of a new project come from: the one the NIF declares (<see cref="BodyTriLaw"/>), read fresh; only a NIF that declares none takes
    ''' the one beside it, by BodySlide's own naming - the NIF's name, or without the _0 / _1 of the two weights, which share one. <paramref name="Falta"/>: the
    ''' declared one that is not there (or is no BodySlide .tri), which no other replaces.</summary>
    Private Shared Function TriDelNif(clave As String, nif As Nifcontent_Class_Manolo) As (Hay As Boolean, Leer As Func(Of FO4_Base_Library.TriFile), Falta As String)
        Dim leido As FO4_Base_Library.TriFile = Nothing
        Dim declarado = BodyTriLaw.De(nif, Config_App.Current.Game = Config_App.Game_Enum.Skyrim,
                                      Function(ruta)
                                          leido = LeerTri(FO4UnifiedMaterial_Class.CorrectMeshPath(ruta))
                                          Return leido IsNot Nothing
                                      End Function)
#If DEBUG Then
        ' WmMismaEscenaGate --mode repeated-names [tri real] directed mutant: the .tri by its name alone (before 27-dec-2026)
        If WM_RenderExtensions.GateMutantOn("cfn-bodytri-ignored") Then declarado = Nothing
#End If
        If declarado.Carga Then Return (True, Function() leido, Nothing)
        If declarado.Ruta IsNot Nothing Then Return (False, Function() Nothing, declarado.Ruta)
        Dim sinExtension = clave.Substring(0, clave.Length - IO.Path.GetExtension(clave).Length), alLado = sinExtension & ".tri"
        If Not FilesDictionary_class.Dictionary.ContainsKey(alLado) AndAlso
           (sinExtension.EndsWith("_0", StringComparison.Ordinal) OrElse sinExtension.EndsWith("_1", StringComparison.Ordinal)) Then alLado = String.Concat(sinExtension.AsSpan(0, sinExtension.Length - 2), ".tri")
        Return (FilesDictionary_class.Dictionary.ContainsKey(alLado), Function() LeerTri(alLado), Nothing)
    End Function

    ''' <summary>The BodySlide .tri of a key of the game's data; Nothing when it is not there or is not one.</summary>
    Private Shared Function LeerTri(clave As String) As FO4_Base_Library.TriFile
        Dim donde As FilesDictionary_class.File_Location = Nothing
        If Not FilesDictionary_class.Dictionary.TryGetValue(clave, donde) Then Return Nothing
        Try
            Return FO4_Base_Library.TriFileParser.ParseTriFromBytes(donde.GetBytes)
        Catch ex As Exception
            Logger.LogLazy(Function() $"[TRI] '{clave}': {ex.GetType().Name}: {ex.Message}")
            Return Nothing
        End Try
    End Function

#If DEBUG Then
    ''' <summary>DEBUG ONLY (WmMismaEscenaGate --mode open-files): the NIF file <paramref name="ruta"/> (outside the indexed Data: an export's output) read as the
    ''' picker's selection reads a NIF, its bytes in place of the dictionary's.</summary>
    Friend Sub LeerArchivoParaArnes(ruta As String)
        Last_key = ruta
        Read_selected(ruta, Nothing, IO.File.ReadAllBytes(ruta))
    End Sub

    ''' <summary>DEBUG ONLY (WmMismaEscenaGate --mode edits / --mode parallel-load, propuesta_rendimiento_nif §4): <paramref name="key"/> read as the picker's selection
    ''' reads it (Read_selected), with <paramref name="antesDeDibujar"/> run on WM's slider set before the view's first render - a view made from zero with an edit
    ''' already in its NIF.</summary>
    Friend Sub LeerParaArnes(key As String, antesDeDibujar As Action(Of SliderSet_Class))
        Last_key = key
        Read_selected(key, antesDeDibujar)
    End Sub
#End If
    ''' <summary>Ola 7e (p7e-09): why no project can be made from the selected NIF, Nothing when it can - a readable NIF whose shapes
    ''' the loader takes none of (TakesShape). The cause is the library's (NifRenderableShape.UntakenShapeSummary: the frame notice's
    ''' reasons, each with its count), so the message names it.</summary>
    Private Function NoUsableShapesNotice() As String
        If selected_slider Is Nothing OrElse selected_slider.Unreadable_NIF Then Return Nothing
        Dim vacia = PrecombinedProject.WhyNot(selected_slider.NIFContent)      ' a precombined shape without geometry: all of them, or no project
        If vacia IsNot Nothing Then Return vacia
        If selected_slider.Shapes.Count > 0 Then Return Nothing
        Dim causas = NifRenderableShape.UntakenShapeSummary(selected_slider.NIFContent)
        If causas = "" Then Return "This NIF has no shapes: no project created."
        Return $"This NIF has no shapes the app can use ({causas}): no project created."
    End Function

    Private Last_key As String = ""
    Private Sub DictionaryPicker_Control1_SelectionChanged(Key As String) Handles DictionaryPicker_Control1.SelectionChanged
        Last_key = Key
        If Key <> "" Then
            Read_selected(Key)
        Else
            EditPreviewControl.WM_RequestReload()
            CheckBox1.Enabled = False
            lblTriDeclarado.Visible = False
        End If
    End Sub

    Private Sub CheckBox1_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBox1.CheckedChanged
        If Last_key <> "" Then Read_selected(Last_key)
    End Sub

    Private Sub ChkAutoConvert_CheckedChanged(sender As Object, e As EventArgs) Handles chkAutoConvert.CheckedChanged
        If _initializingUI Then Exit Sub
        WM_Config.Current.Setting_AutoConvertNif = chkAutoConvert.Checked
        ' Re-leer en los DOS sentidos, igual que los otros checks de la barra. Sin esto, destildar no
        ' preguntaba nada: el picker no vuelve a disparar SelectionChanged si se reclica el mismo item,
        ' asi que el prompt reactivado no aparecia hasta elegir OTRO nif.
        If Last_key <> "" Then Read_selected(Last_key)
    End Sub


End Class