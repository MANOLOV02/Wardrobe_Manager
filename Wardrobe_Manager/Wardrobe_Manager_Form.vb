' -----------------------------------------------------------------------------
'  Nombre del programa:  Wardrobe Manager – FO4 / SSE Wardrobe Manager
'  Copyright (C) 2025  ManoloV02 (https://github.com/MANOLOV02)
'
'  Créditos de terceros: LICENSE_CREDITS.txt y THIRD-PARTY-NOTICES.md, en la raíz del
'  repositorio, que son los que VIAJAN en el paquete. Acá NO va la lista.
'
'  ⛔ Acá había una copia de la lista y se desincronizó: declaraba
'     "ICSharpCode.SharpZipLib.dll – GPL-3.0 with linking exception", que era la licencia
'     del paquete 0.85.x. Lo que se distribuye es SharpZipLib 1.4.2, que es MIT. Una ley en
'     dos lugares diverge sola; quien reciba el fuente por GPL-3 §6 leía dos licencias
'     distintas para la misma dependencia. Por eso queda un puntero y no una copia.
'
'  This program is free software: you can redistribute it and/or modify
'  it under the terms of the GNU General Public License as published by
'  the Free Software Foundation, either version 3 of the License, or
'  (at your option) any later version.
'
'  This program is distributed in the hope that it will be useful,
'  but WITHOUT ANY WARRANTY; without even the implied warranty of
'  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'  GNU General Public License for more details.
'
'  You should have received a copy of the GNU General Public License
'  along with this program.  If not, see <https://www.gnu.org/licenses/>.
' -----------------------------------------------------------------------------
' Version Uploaded of Wardrobe 3.2.0
Imports System.Collections.Concurrent
Imports System.ComponentModel
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices.JavaScript.JSType
Imports System.Windows.Forms.VisualStyles.VisualStyleElement
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.ToolTip
Imports System.Xml.Linq
Imports NiflySharp.Enums

Public Class Wardrobe_Manager_Form


    Public Class Directorios

        Public Shared ReadOnly Property Fallout4data As String
            Get
                Return Config_App.Current.FO4EDataPath
            End Get
        End Property
        Public Shared ReadOnly Property Fallout4Textures As String
            Get
                Return IO.Path.Combine(Config_App.Current.FO4EDataPath, "Textures")
            End Get
        End Property

        Public Shared ReadOnly Property Fallout4Materials As String
            Get
                Return IO.Path.Combine(Config_App.Current.FO4EDataPath, "Materials")
            End Get
        End Property
        Public Shared ReadOnly Property Fallout4Meshes As String
            Get
                Return IO.Path.Combine(Config_App.Current.FO4EDataPath, "Meshes")
            End Get
        End Property

        Public Shared ReadOnly Property SliderPresetsRoot As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "SliderPresets")
            End Get
        End Property
        Public Shared ReadOnly Property PosesSAMRoot As String
            Get
                Return IO.Path.Combine(Config_App.Current.FO4EDataPath, "F4SE\Plugins\SAF\Poses\Exports")
            End Get
        End Property
        Public Shared ReadOnly Property PosesBSRoot As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "PoseData")
            End Get
        End Property
        Public Shared ReadOnly Property LooksMenuWMSliders As String
            Get
                Return IO.Path.Combine(Config_App.Current.FO4EDataPath, "F4SE\Plugins\F4EE\Sliders\FO4WM_Manolo.esp\sliders.json")
            End Get
        End Property

        Public Shared ReadOnly Property SliderSetsRoot As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "SliderSets")
            End Get
        End Property
        Public Shared ReadOnly Property CBBESliderCategories As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "SliderCategories")
            End Get
        End Property
        ''' <summary>pre-S7 paso 14c (decisiones del usuario del 16-dic): the skeleton of the uses that cannot work without one (the pose
        ''' import, the skeleton picker's start): the chosen one, else THE GAME'S OWN (SkeletonInstance.RutaDelEsqueletoParaUnUsoQueLoRequiere,
        ''' the one seat; before, BodySlide's res\skeleton_fo4.nif in any game).</summary>
        Public Shared ReadOnly Property SkeletonPath As String
            Get
                Return SkeletonInstance.RutaDelEsqueletoParaUnUsoQueLoRequiere()
            End Get
        End Property
        Public Shared ReadOnly Property SliderSets_Processed As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "SliderSets\Procesados")
            End Get
        End Property
        Public Shared ReadOnly Property SliderSets_Discarded As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "SliderSets\Descartados")
            End Get
        End Property
        Public Shared ReadOnly Property ShapedataRoot As String
            Get
                Return IO.Path.Combine(WM_Config.BsPath, "ShapeData\")
            End Get
        End Property
        Public Shared ReadOnly Property SharedTexturesPath As String
            Get
                Return IO.Path.Combine(Config_App.Current.FO4EDataPath, TexturesPrefix & "ManoloCloned\ManoloShared")
            End Get
        End Property

    End Class

    Public OSP_Files As New List(Of OSP_Project_Class)
    Private Last_List_focused As System.Windows.Forms.ListView = ListViewSources
    Private _LastLeeShapesRequestKey As String = ""
    Private _LeeShapesPending As Boolean = False
    Private Default_Pack_Name As String = "WM Default Pack"
    Private _RefreshingTargetsFromDisk As Boolean = False

    Private Sub Habilita_deshabilita()
        Me.SuspendLayout()
        Dim fullpack As Boolean = Full_packs_Selected()
        Dim normalUi As Boolean = Me.Enabled
        Dim externalLock As Boolean = _ExternalEditActive
        Dim editable As Boolean = normalUi AndAlso Not externalLock

        ' Navigation / project-changing controls
        ListViewSources.Enabled = editable
        ListViewTargets.Enabled = editable
        ComboboxPacks.Enabled = editable
        RadioButton1.Enabled = editable
        RadioButton2.Enabled = editable
        RadioButton3.Enabled = editable

        ' Filters and list rebuild controls
        TextBox_SourceName.Enabled = editable
        TextBox2.Enabled = editable
        TextBox_TargetName.Enabled = editable
        ShowCollectionsCheck.Enabled = editable
        ShowCBBECheck.Enabled = editable
        CheckShowpacks.Enabled = editable
        DeepAnalize_check.Enabled = editable
        CheckBoxReloadDict.Enabled = editable
        RefreshButton.Enabled = editable
        NewPackButton.Enabled = editable
        ButtonCreateFromNif.Enabled = editable

        ' Source actions
        MovetoDiscardedButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 0 AndAlso fullpack
        CopytoPackButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 0 AndAlso ComboboxPacks.SelectedIndex <> -1
        EditButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count = 1
        MoveToProcessedButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 0 AndAlso fullpack
        MergeButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 1 AndAlso ComboboxPacks.SelectedIndex <> -1
        MergeIntoTargetButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 0 AndAlso ComboboxPacks.SelectedIndex <> -1 AndAlso ListViewTargets.SelectedIndices.Count > 0
        MergeInSelectedButton.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 0 AndAlso ComboboxPacks.SelectedIndex <> -1 AndAlso ListViewTargets.SelectedIndices.Count > 0
        ButtonSourceInternalEdit.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count = 1
        ButtonDeleteSource.Enabled = editable AndAlso ListViewSources.SelectedIndices.Count > 0

        ' Target actions
        ExtractSingleButton.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count > 0
        RenameButton.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count = 1
        EditTargetButton.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count = 1
        ButtonEditInternally.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count = 1
        ButtonDelete.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count > 0
        CloneButton.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count > 0
        ButtonBuildSingles.Enabled = editable AndAlso ListViewTargets.SelectedIndices.Count > 0
        ButtonBuildFullPack.Enabled = editable AndAlso ComboboxPacks.SelectedIndex <> -1

        ' Keep preview controls active during external editing
        ComboBoxPresets.Enabled = normalUi
        ComboBoxPoses.Enabled = normalUi
        ButtonLoadHkxPose.Enabled = normalUi AndAlso Not SingleBoneCheck.Checked
        SingleBoneCheck.Enabled = normalUi
        RecalculateNormalsCheck.Enabled = normalUi
        ButtonLightRigSettings.Enabled = normalUi
        ButtonPreviewSelected.Enabled = normalUi
        ButtonDataSheetSelected.Enabled = normalUi
        ComboBoxSize.Enabled = normalUi
        ButtonSkeleton.Enabled = normalUi
        CheckBoxFixUncloned.Enabled = normalUi AndAlso CloneMaterialsCheck.Checked AndAlso DeepAnalize_check.Checked

        If SkeletonInstance.Default.HasSkeleton = True Then
            ButtonSkeleton.ForeColor = Color.Black
        Else
            ButtonSkeleton.ForeColor = Color.Red
        End If
        Me.ResumeLayout(True)
    End Sub
    Private Function GetCurrentSourceSelectionKey() As String
        If Not IsNothing(ListViewSources.FocusedItem) Then
            Return ListViewSources.FocusedItem.Name
        End If

        If ListViewSources.SelectedItems.Count > 0 Then
            Return ListViewSources.SelectedItems(0).Name
        End If

        Return ""
    End Function

    Private Function GetCurrentPackFilename() As String
        If ComboboxPacks.SelectedIndex <> -1 Then
            Dim selectedPack As OSP_Project_Class = TryCast(ComboboxPacks.SelectedItem, OSP_Project_Class)
            If Not IsNothing(selectedPack) Then
                Return selectedPack.Filename
            End If
        End If

        Return ""
    End Function

    Private Sub Rebuild_Packs_Combo(Optional selectedPackFilename As String = "")
        ComboboxPacks.Items.Clear()

        For Each osp In OSP_Files.OrderBy(Function(pf) pf.Nombre)
            If osp.IsManoloPack Then
                ComboboxPacks.Items.Add(osp)
            End If
        Next

        If ComboboxPacks.Items.Count = 0 Then
            Create_Default_Pack()
        End If

        If selectedPackFilename <> "" Then
            For i = 0 To ComboboxPacks.Items.Count - 1
                Dim pack = CType(ComboboxPacks.Items(i), OSP_Project_Class)
                If pack.Filename.Equals(selectedPackFilename, StringComparison.OrdinalIgnoreCase) Then
                    ComboboxPacks.SelectedIndex = i
                    Exit Sub
                End If
            Next
        End If

        If ComboboxPacks.Items.Count > 0 Then
            ComboboxPacks.SelectedIndex = 0
        End If
    End Sub

    Private Sub Rebuild_Source_List(Optional selectionKey As String = "")
        If String.IsNullOrEmpty(selectionKey) Then
            selectionKey = GetCurrentSourceSelectionKey()
        End If
        Dim totalSteps As Integer = OSP_Files.Count
        ProgressBar1.Minimum = 0
        ProgressBar1.Maximum = Math.Max(totalSteps, 1)
        ProgressBar1.Value = 0

        Dim tmp As New List(Of ListViewItem)

        For Each osp In OSP_Files.OrderBy(Function(pf) pf.Nombre)
            If ShowCBBECheck.Checked OrElse osp.Nombre.StartsWith("CBBE") = False Then
                For Each sliderSet In osp.SliderSets.OrderBy(Function(pf) pf.Nombre)
                    If (Not osp.IsManoloPack OrElse CheckShowpacks.Checked) AndAlso
                   (String.IsNullOrEmpty(TextBox2.Text) OrElse
                    sliderSet.Nombre.Contains(TextBox2.Text, StringComparison.OrdinalIgnoreCase) OrElse
                    sliderSet.DescriptionValue.Contains(TextBox2.Text, StringComparison.OrdinalIgnoreCase) OrElse
                    osp.Filename_WithoutPath.Contains(TextBox2.Text, StringComparison.OrdinalIgnoreCase) OrElse
                    sliderSet.OutputPathValue.Contains(TextBox2.Text, StringComparison.OrdinalIgnoreCase) OrElse
                    sliderSet.OutputFileValue.Contains(TextBox2.Text, StringComparison.OrdinalIgnoreCase)) Then

                        If osp.SliderSets.Count = 1 OrElse
                       (ShowCollectionsCheck.Checked AndAlso Not osp.IsManoloPack) OrElse
                       (CheckShowpacks.Checked AndAlso osp.IsManoloPack) Then

                            Dim lvi = New ListViewItem({sliderSet.Nombre, sliderSet.DescriptionValue, osp.Filename_WithoutPath}) With {
                                .Tag = sliderSet,
                                .Name = sliderSet.Nombre + sliderSet.ParentOSP.Nombre
                            }
                            tmp.Add(lvi)

                        End If
                    End If
                Next
            End If
            ProgressBar1.Value = Math.Min(ProgressBar1.Value + 1, ProgressBar1.Maximum)
        Next

        ListViewSources.BeginUpdate()
        ListViewSources.Items.Clear()

        If tmp.Count > 0 Then
            ListViewSources.Items.AddRange(tmp.ToArray())
        End If

        If selectionKey <> "" Then
            Dim choosedSource As ListViewItem = ListViewSources.Items.Find(selectionKey, False).FirstOrDefault
            If Not IsNothing(choosedSource) Then
                ListViewSources.FocusedItem = choosedSource
                choosedSource.Selected = True
                choosedSource.EnsureVisible()
            End If
        End If

        ListViewSources.EndUpdate()
    End Sub
    Private ReadOnly OSP_FileWriteTicks As New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)
    Private Async Function Refresh_OSP_Files_From_Disk() As Task
        If firstime Then Exit Function

        Habilita_deshabilita()
        _LastLeeShapesRequestKey = ""

        Dim deepAnalyze = DeepAnalize_check.Checked
        Dim cloneMaterialsEnabled = CloneMaterialsCheck.Checked AndAlso CheckBoxFixUncloned.Checked
        Dim collectedOsps As New List(Of OSP_Project_Class)

        Try
            Empieza_Procesos(0)

            Dim oldSourceKey As String = GetCurrentSourceSelectionKey()
            Dim oldPackFilename As String = GetCurrentPackFilename()

            Dim diskFiles = FilesDictionary_class.EnumerateFilesWithSymlinkSupport(Directorios.SliderSetsRoot, "*.osp", False).ToList()

            Dim diskTicks As New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)
            For Each path In diskFiles
                diskTicks(path) = IO.File.GetLastWriteTimeUtc(path).Ticks
            Next

            Dim currentByPath As New Dictionary(Of String, OSP_Project_Class)(StringComparer.OrdinalIgnoreCase)


            For Each osp In OSP_Files
                currentByPath(osp.Filename) = osp
            Next

            Dim removedPaths = currentByPath.Keys.Except(diskTicks.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(Function(p) p).ToList()
            Dim addedPaths = diskTicks.Keys.Except(currentByPath.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(Function(p) p).ToList()
            Dim changedPaths = diskTicks.
            Where(Function(kvp) currentByPath.ContainsKey(kvp.Key) AndAlso
                                (Not OSP_FileWriteTicks.ContainsKey(kvp.Key) OrElse OSP_FileWriteTicks(kvp.Key) <> kvp.Value)).
            Select(Function(kvp) kvp.Key).
            OrderBy(Function(p) p).
            ToList()

            Dim totalSteps As Integer = removedPaths.Count + addedPaths.Count + changedPaths.Count
            ProgressBar1.Minimum = 0
            ProgressBar1.Maximum = Math.Max(totalSteps, 1)
            ProgressBar1.Value = 0

            For Each removedPath In removedPaths
                Dim ospToRemove = currentByPath(removedPath)
                OSP_Files.Remove(ospToRemove)
                OSP_FileWriteTicks.Remove(removedPath)
                ProgressBar1.Value = Math.Min(ProgressBar1.Value + 1, ProgressBar1.Maximum)
            Next

            For Each changedPath In changedPaths
                Dim oldOsp = currentByPath(changedPath)
                Dim newOsp = Await Task.Run(Function() New OSP_Project_Class(changedPath, deepAnalyze, CreateCollectLoadContext(deepAnalyze, cloneMaterialsEnabled)))

                If DeepAnalize_check.Checked Then
                    For Each slider In newOsp.SliderSets
                        slider.UnloadShapeData(False)
                    Next
                End If

                Dim idx = OSP_Files.IndexOf(oldOsp)
                If idx >= 0 Then
                    OSP_Files(idx) = newOsp
                Else
                    OSP_Files.Add(newOsp)
                End If

                OSP_FileWriteTicks(changedPath) = diskTicks(changedPath)
                collectedOsps.Add(newOsp)
                ProgressBar1.Value = Math.Min(ProgressBar1.Value + 1, ProgressBar1.Maximum)
            Next

            For Each addedPath In addedPaths
                Dim newOsp = Await Task.Run(Function() New OSP_Project_Class(addedPath, deepAnalyze, CreateCollectLoadContext(deepAnalyze, cloneMaterialsEnabled)))

                If DeepAnalize_check.Checked Then
                    For Each slider In newOsp.SliderSets
                        slider.UnloadShapeData(False)
                    Next
                End If

                OSP_Files.Add(newOsp)
                OSP_FileWriteTicks(addedPath) = diskTicks(addedPath)
                collectedOsps.Add(newOsp)
                ProgressBar1.Value = Math.Min(ProgressBar1.Value + 1, ProgressBar1.Maximum)
            Next

            Rebuild_Packs_Combo(oldPackFilename)
            Rebuild_Source_List(oldSourceKey)
            Lee_Listbox_Targets()
            Relee_Poses()
            Relee_Presets()

            ProcessCollectedLoadIssues(collectedOsps, Ovewrite_DataFiles.Checked)

        Catch ex As Exception
            MsgBox(ex.ToString)
        End Try

        Termina_Procesos()
    End Function

    Private Async Function Lee_Listbox() As Task
        If firstime = True Then Return
        Habilita_deshabilita()
        _LastLeeShapesRequestKey = ""

        Try
            If CheckBoxReloadDict.Checked Then
                Await Diccionario()
                CheckBoxReloadDict.Checked = False
            End If

            ' 0) Deshabilitamos UI
            Empieza_Procesos(0)

            ' Guardar selecciones previas
            Dim oldList_Source = "None"
            Dim oldList_Target = "None"
            Dim olds = Determina_Seleccionado_y_CambiaNombres(0)
            Dim oldt = Determina_Seleccionado_y_CambiaNombres(1)
            If Not IsNothing(olds) Then
                oldList_Source = olds.Nombre + olds.ParentOSP.Nombre
            End If
            If Not IsNothing(oldt) Then
                oldList_Target = oldt.Nombre + oldt.ParentOSP.Nombre
            End If

            Dim oldPackFilename As String = GetCurrentPackFilename()
            ' Limpiar UI
            ListViewSources.Items.Clear()
            ComboboxPacks.Items.Clear()
            WM_SliderPresets.Presets.Clear()
            WM_SliderPresets.Poses.Clear()
            WM_SliderPresets.LoadCategories(Directorios.CBBESliderCategories)
            WM_SliderPresets.LoadDefaultPose()
            WM_SliderPresets.LoadPosesSAM(Directorios.PosesSAMRoot)
            WM_SliderPresets.LoadPosesBS(Directorios.PosesBSRoot)
            SkeletonInstance.Default.LoadFromConfig(False, False)

            OSP_Files.Clear()
            OSP_FileWriteTicks.Clear()

            ' 0) Presets
            Dim filesPresets = FilesDictionary_class.EnumerateFilesWithSymlinkSupport(Directorios.SliderPresetsRoot, "*.xml", False).ToList

            ' 1) Preparamos la lista de archivos
            Dim files = FilesDictionary_class.EnumerateFilesWithSymlinkSupport(Directorios.SliderSetsRoot, "*.osp", False).ToList()
            ProgressBar1.Value = 0
            ProgressBar1.Maximum = files.Count + filesPresets.Count
            ProgressBar1.Value = 0

            For Each xm In filesPresets
                WM_SliderPresets.LoadFromXml(xm)
                ProgressBar1.Value += 1
            Next

            HighHeels.Registry.Reload()

            ' Pre-scan paralelo: parsea el XML de cada OSP solo para contar <SliderSet> nodes.
            ' Es cheap (~1-5 ms por OSP) y nos da el total real de sliders para que la
            ' ProgressBar refleje trabajo real (sliders) y no unidades de archivo (OSPs).
            Dim totalSliders As Integer = 0
            Await Task.Run(Sub()
                               Parallel.ForEach(files, Sub(fil)
                                                           Try
                                                               Dim xdoc As New Xml.XmlDocument()
                                                               xdoc.Load(fil)
                                                               Dim n = xdoc.DocumentElement.SelectNodes("SliderSet").Count
                                                               System.Threading.Interlocked.Add(totalSliders, n)
                                                           Catch
                                                           End Try
                                                       End Sub)
                           End Sub)
            ' Style = Continuous para defeat la animacion smooth-chase de WinForms ProgressBar.
            ' En Blocks (default), cada Value change dispara una animacion easing y con
            ' miles de updates seguidos la barra nunca alcanza el valor real.
            ProgressBar1.Style = ProgressBarStyle.Continuous
            ProgressBar1.Maximum = Math.Max(1, totalSliders)
            ProgressBar1.Value = 0

            ' 2) Parsear en background SALVO DEEP CHECK
            Dim deepAnalyze = DeepAnalize_check.Checked
            Dim cloneMaterialsEnabled = CloneMaterialsCheck.Checked AndAlso CheckBoxFixUncloned.Checked
            Dim allOSPs = New ConcurrentBag(Of OSP_Project_Class)()

            OSD_Class.FileLocks.Clear()

            ' Limpieza inicial: texturas residuales + bytes cache + readers de BA2.
            ' Arrancamos con el heap lo mas limpio posible.
            Try
                preview_Control.Model.CleanTextures()
            Catch
            End Try
            FilesDictionary_class.PurgeCachesAndReaders()
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce
            GC.Collect(2, GCCollectionMode.Forced, blocking:=True, compacting:=True)
            GC.WaitForPendingFinalizers()

            ' Pausamos el LRU auto-eviction durante el bulk. NO usamos Default_Memory=1
            ' porque eso produce una race: Worker B puede evictar el slider de Worker A
            ' mientras Worker A todavia esta en medio de Load_and_Check_Shapedata
            ' (especialmente en BuildCloneMaterialPendingIssue post-Remember). Con el
            ' pause, solo el worker dueño limpia sus propios sliders via el loop
            ' "For Each slider In osp.SliderSets: slider.UnloadShapeData(False)" del
            ' parallel body post-ctor. Sin races.
            Dim savedMemoryPause = OSP_Project_Class.Default_Memory_Pause
            OSP_Project_Class.Default_Memory_Pause = True

            Dim processedSliderCount As Integer = 0
            Dim lastPostedTicks As Long = 0
            Dim lastPostedCount As Integer = 0
            Dim postGateLock As New Object()
            Dim maxSliders As Integer = ProgressBar1.Maximum  ' snapshot para acceso desde workers

            ' Callback que se invoca DENTRO de Lee_Slidersets despues de cada sliderset procesado.
            ' Ademas de reportar progreso, cada 50 slidersets forzamos un Gen2 compactante
            ' para evitar que el heap crezca sin limite durante el bulk de cientos de NIFs
            ' cargados/descargados secuencialmente dentro de cada worker.
            Dim reportSliderProgress As Action = Sub()
                                                     Dim currentSliders = System.Threading.Interlocked.Increment(processedSliderCount)
                                                     Dim shouldPost = False
                                                     Dim shouldGc = False
                                                     SyncLock postGateLock
                                                         Dim nowTicks = Date.UtcNow.Ticks
                                                         Dim msSinceLast = (nowTicks - lastPostedTicks) / TimeSpan.TicksPerMillisecond
                                                         Dim deltaCount = currentSliders - lastPostedCount
                                                         If currentSliders >= maxSliders OrElse msSinceLast > 50 OrElse deltaCount >= 20 Then
                                                             shouldPost = True
                                                             lastPostedTicks = nowTicks
                                                             lastPostedCount = currentSliders
                                                         End If
                                                     End SyncLock

                                                     ' GC cada 50 slidersets — solo en deep analyze porque ahi se cargan
                                                     ' miles de NIFs que llenan la LOH. Sin deep no se toca shapedata,
                                                     ' la LOH queda vacia y el GC+LOH compaction es overhead puro.
                                                     If deepAnalyze AndAlso (currentSliders Mod 50) = 0 Then shouldGc = True

                                                     If shouldPost Then
                                                         Try
                                                             Me.BeginInvoke(Sub()
                                                                                ProgressBar1.Value = Math.Min(currentSliders, ProgressBar1.Maximum)
                                                                            End Sub)
                                                         Catch
                                                         End Try
                                                     End If

                                                     If shouldGc Then
                                                         Try
                                                             ' Purga caches del FilesDictionary + GC Gen2 compactante CON LOH.
                                                             ' Clave: CompactOnce en LargeObjectHeapCompactionMode fuerza a compactar
                                                             ' la LOH (donde van los vertex buffers de NIF >=85KB). Sin esto, el
                                                             ' parametro compacting:=True solo compacta la SOH y la LOH queda
                                                             ' fragmentada reteniendo GBs de paginas committed pero vacias.
                                                             FilesDictionary_class.PurgeCachesAndReaders()
                                                             System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce
                                                             GC.Collect(2, GCCollectionMode.Forced, blocking:=True, compacting:=True)
                                                         Catch
                                                         End Try
                                                     End If
                                                 End Sub

            Try
                Await Task.Run(Sub()
                                   Parallel.ForEach(files, Sub(fil)
                                                               Dim osp = New OSP_Project_Class(fil, deepAnalyze, CreateCollectLoadContext(deepAnalyze, cloneMaterialsEnabled), reportSliderProgress)
                                                               allOSPs.Add(osp)
                                                               If deepAnalyze Then
                                                                   For Each slider In osp.SliderSets
                                                                       slider.UnloadShapeData(False)
                                                                   Next
                                                               End If
                                                           End Sub)
                               End Sub)
            Finally
                ' Restaurar el LRU pause flag y forzar GC final para liberar todo lo acumulado.
                OSP_Project_Class.Default_Memory_Pause = savedMemoryPause
                Try
                    ' Final GC con LOH compaction: libera todo lo que quedo de vertex buffers
                    ' en la LOH y devuelve las paginas committed al OS.
                    FilesDictionary_class.PurgeCachesAndReaders()
                    System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce
                    GC.Collect(2, GCCollectionMode.Forced, blocking:=True, compacting:=True)
                    GC.WaitForPendingFinalizers()
                    System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce
                    GC.Collect(2, GCCollectionMode.Forced, blocking:=True, compacting:=True)
                Catch
                End Try
            End Try
            ' 3) Ya en UI thread: llenar ComboBox y OSP_Files
            For Each osp In allOSPs.OrderBy(Function(pf) pf.Nombre)
                OSP_Files.Add(osp)
                OSP_FileWriteTicks(osp.Filename) = IO.File.GetLastWriteTimeUtc(osp.Filename).Ticks
            Next

            ' 4) Construir la lista de ListViewItem con el filtro original
            Rebuild_Packs_Combo(oldPackFilename)
            Rebuild_Source_List(oldList_Source)

            ' 5) Restaurar selección
            Dim Choosed_Source As ListViewItem = ListViewSources.Items.Find(oldList_Source, False).FirstOrDefault
            Dim Choosed_Target As ListViewItem = ListViewTargets.Items.Find(oldList_Target, False).FirstOrDefault
            If Not IsNothing(Choosed_Source) Then ListViewSources.FocusedItem = Choosed_Source : Choosed_Source.Selected = True
            If Not IsNothing(Choosed_Target) Then ListViewTargets.FocusedItem = Choosed_Target : Choosed_Target.Selected = True

            Relee_Poses()
            Relee_Presets()

            ProcessCollectedLoadIssues(OSP_Files, Ovewrite_DataFiles.Checked)
        Catch ex As Exception
            MsgBox(ex.ToString)
        End Try
        Termina_Procesos()
    End Function
    Private Sub Create_Default_Pack()
        Dim defaultPackPath = Path.Combine(Directorios.SliderSetsRoot, Default_Pack_Name + ".osp")
        If IO.File.Exists(defaultPackPath) Then Exit Sub
        Dim defaultPack = OSP_Project_Class.Create_New(defaultPackPath, False, True)
        OSP_FileWriteTicks(defaultPack.Filename) = IO.File.GetLastWriteTimeUtc(defaultPack.Filename).Ticks

        If Not IsNothing(defaultPack) Then
            OSP_Files.Add(defaultPack)
            ComboboxPacks.Items.Add(defaultPack)
        End If
    End Sub

    Private Sub Lee_Listbox_Targets()
        Habilita_deshabilita()

        Dim oldSel As String = GetCurrentTargetSelectionKey()

        Refresh_Selected_Pack_From_Disk()
        Rebuild_Target_List(oldSel)

        Habilita_deshabilita()
    End Sub
    Private Function GetCurrentTargetSelectionKey() As String
        If Not IsNothing(ListViewTargets.FocusedItem) Then
            Return ListViewTargets.FocusedItem.Name
        End If

        If ListViewTargets.SelectedItems.Count > 0 Then
            Return ListViewTargets.SelectedItems(0).Name
        End If

        Return ""
    End Function

    Private Sub Rebuild_Target_List(Optional selectionKey As String = "")
        If String.IsNullOrEmpty(selectionKey) Then
            selectionKey = GetCurrentTargetSelectionKey()
        End If

        ListViewTargets.BeginUpdate()
        ListViewTargets.Items.Clear()

        If ComboboxPacks.SelectedIndex = -1 Then
            ListViewTargets.EndUpdate()
            Exit Sub
        End If

        Dim selectedPack As OSP_Project_Class = TryCast(ComboboxPacks.SelectedItem, OSP_Project_Class)
        If IsNothing(selectedPack) Then
            ListViewTargets.EndUpdate()
            Exit Sub
        End If

        Dim tmp As New List(Of ListViewItem)

        For Each sliderSet As SliderSet_Class In selectedPack.SliderSets.OrderBy(Function(pf) pf.Nombre)
            Dim item = New ListViewItem({sliderSet.Nombre, sliderSet.DescriptionValue, sliderSet.ParentOSP.Filename_WithoutPath}) With {
            .Tag = sliderSet,
            .Name = sliderSet.Nombre + sliderSet.ParentOSP.Nombre
        }
            tmp.Add(item)
        Next

        If tmp.Count > 0 Then
            ListViewTargets.Items.AddRange(tmp.ToArray())
        End If

        If selectionKey <> "" Then
            Dim choosedTarget As ListViewItem = ListViewTargets.Items.Find(selectionKey, False).FirstOrDefault
            If Not IsNothing(choosedTarget) Then
                ListViewTargets.FocusedItem = choosedTarget
                choosedTarget.Selected = True
                choosedTarget.EnsureVisible()
            End If
        End If

        ListViewTargets.EndUpdate()
    End Sub

    Private Sub Refresh_Selected_Pack_From_Disk()
        If _RefreshingTargetsFromDisk Then Exit Sub
        If ComboboxPacks.SelectedIndex = -1 Then Exit Sub

        Dim selectedPack As OSP_Project_Class = TryCast(ComboboxPacks.SelectedItem, OSP_Project_Class)
        If IsNothing(selectedPack) Then Exit Sub

        Dim selectedPackPath As String = selectedPack.Filename
        If String.IsNullOrWhiteSpace(selectedPackPath) Then Exit Sub

        _RefreshingTargetsFromDisk = True

        Try
            If IO.File.Exists(selectedPackPath) = False Then
                OSP_Files.Remove(selectedPack)
                OSP_FileWriteTicks.Remove(selectedPackPath)
                Rebuild_Packs_Combo("")
                Exit Sub
            End If

            Dim diskTick As Long = IO.File.GetLastWriteTimeUtc(selectedPackPath).Ticks
            Dim needsReload As Boolean =
            (Not OSP_FileWriteTicks.ContainsKey(selectedPackPath)) OrElse
            (OSP_FileWriteTicks(selectedPackPath) <> diskTick)

            If needsReload = False Then Exit Sub

            Dim newPack As New OSP_Project_Class(selectedPackPath, DeepAnalize_check.Checked, CreateSingleReloadContext())

            If DeepAnalize_check.Checked Then
                For Each slider In newPack.SliderSets
                    slider.UnloadShapeData(False)
                Next
            End If

            Dim idx = OSP_Files.IndexOf(selectedPack)
            If idx >= 0 Then
                OSP_Files(idx) = newPack
            Else
                OSP_Files.Add(newPack)
            End If

            OSP_FileWriteTicks(selectedPackPath) = diskTick
            Rebuild_Packs_Combo(selectedPackPath)
            ProcessCollectedLoadIssues({newPack}, Ovewrite_DataFiles.Checked)

        Finally
            _RefreshingTargetsFromDisk = False
        End Try
    End Sub
    Private Function BuildLeeShapesRequestKey() As String
        Dim selectedSourceName As String = ""
        Dim selectedTargetName As String = ""
        Dim focusedListName As String = ""
        Dim presetName As String = ""
        Dim poseName As String = ""

        If ListViewSources.SelectedItems.Count > 0 Then
            Dim src = TryCast(ListViewSources.SelectedItems(0).Tag, SliderSet_Class)
            If Not IsNothing(src) Then selectedSourceName = src.ParentOSP.Filename & "|" & src.Nombre
        End If

        If ListViewTargets.SelectedItems.Count > 0 Then
            Dim trg = TryCast(ListViewTargets.SelectedItems(0).Tag, SliderSet_Class)
            If Not IsNothing(trg) Then selectedTargetName = trg.ParentOSP.Filename & "|" & trg.Nombre
        End If

        If Not IsNothing(Last_List_focused) Then focusedListName = Last_List_focused.Name
        If ComboBoxPresets.SelectedIndex <> -1 Then presetName = ComboBoxPresets.SelectedItem.ToString
        If ComboBoxPoses.SelectedIndex <> -1 Then poseName = ComboBoxPoses.SelectedItem.ToString

        Return String.Join("||", {
        RadioButton1.Checked.ToString,
        RadioButton2.Checked.ToString,
        RadioButton3.Checked.ToString,
        focusedListName,
        selectedSourceName,
        selectedTargetName,
        presetName,
        poseName,
        ComboBoxSize.SelectedIndex.ToString(Global.System.Globalization.CultureInfo.InvariantCulture),
        SingleBoneCheck.Checked.ToString,
        RecalculateNormalsCheck.Checked.ToString,
        preview_Control?.Visible.ToString,
        ListView2.Visible.ToString})
    End Function

    Private Sub RequestLeeShapes(Optional force As Boolean = False)
        If _Procesando Then Exit Sub
        If _LeeShapesPending Then Exit Sub

        ' The view dropped its scene because its project was emptied (WM_SceneReleased): the same selection has to be drawn again.
        Dim key = BuildLeeShapesRequestKey()
        If force = False AndAlso Not preview_Control.WM_SceneReleased() AndAlso String.Equals(_LastLeeShapesRequestKey, key, StringComparison.Ordinal) Then Exit Sub

        _LeeShapesPending = True
        BeginInvoke(Sub()
                        Try
                            _LeeShapesPending = False
                            Dim currentKey = BuildLeeShapesRequestKey()
                            If force = False AndAlso Not preview_Control.WM_SceneReleased() AndAlso String.Equals(_LastLeeShapesRequestKey, currentKey, StringComparison.Ordinal) Then Exit Sub
                            _LastLeeShapesRequestKey = currentKey
                            Lee_Shapes()
                        Catch
                            _LeeShapesPending = False
                        End Try
                    End Sub)
    End Sub


    ''' <summary>Back from a form that drew on its own preview: this one is painted again, or drawn again when its project was emptied
    ''' meanwhile.</summary>
    Private Sub RefrescarVista()
        If preview_Control.WM_SceneReleased() Then RequestLeeShapes() Else preview_Control.RefreshRender()
    End Sub

    Private Sub Lee_Shapes()
        Dim Seleccionado As SliderSet_Class = Nothing
        If RadioButton1.Checked OrElse (RadioButton3.Checked AndAlso Last_List_focused Is ListViewSources) Then
            Seleccionado = Determina_Seleccionado_y_CambiaNombres(0)
        End If
        If RadioButton2.Checked OrElse (RadioButton3.Checked AndAlso Last_List_focused Is ListViewTargets) Then
            Seleccionado = Determina_Seleccionado_y_CambiaNombres(1)
        End If
        ListView2.Items.Clear()
        Dim Selected_Combo_Preset As SlidersPreset_Class = Nothing
        Dim Selected_Combo_Pose As Poses_class = Nothing
        If ComboBoxPresets.SelectedIndex <> -1 Then WM_SliderPresets.Presets.TryGetValue(ComboBoxPresets.Items(ComboBoxPresets.SelectedIndex), Selected_Combo_Preset)
        If ComboBoxPoses.SelectedIndex <> -1 Then WM_SliderPresets.Poses.TryGetValue(ComboBoxPoses.Items(ComboBoxPoses.SelectedIndex), Selected_Combo_Pose)
        If IsNothing(Seleccionado) Then
            ' nothing selected and the project on screen is gone: the view says so instead of keeping its image
            If preview_Control.WM_SceneReleased() Then preview_Control.Update_Render(Nothing, False, Selected_Combo_Preset, Selected_Combo_Pose, ComboBoxSize.SelectedIndex)
            Exit Sub
        End If
        If Seleccionado.Unreadable_Project Then
            preview_Control.Update_Render(Seleccionado, False, Selected_Combo_Preset, Selected_Combo_Pose, ComboBoxSize.SelectedIndex)
            Exit Sub
        End If
        Label6.Visible = False
        Physics_Label.Visible = False
        Cursor.Current = Cursors.WaitCursor
        Dim it As ListViewItem
        If OSP_Project_Class.Load_and_Check_Shapedata(Seleccionado, False) = False Then
            preview_Control.Update_Render(Seleccionado, False, Selected_Combo_Preset, Selected_Combo_Pose, ComboBoxSize.SelectedIndex)
            Exit Sub
        End If
        ' Después del load: antes se leía el HH ANTES de cargar la shapedata, así que el piso del
        ' preview usaba el valor de la selección anterior (o 0 tras un unload) en el primer click.
        preview_Control.Model.FloorOffset = -Seleccionado.HighHeelHeight

        If Seleccionado.HasPhysics Then
            Physics_Label.Visible = True
        End If

        ' Columns: Shape/Output | Type | Local | HighHeel | Datafolder/Output dir
        ' Output row has no shape type — empty dash.
        it = New ListViewItem({Seleccionado.OutputFileValue, "—", "Output", Seleccionado.OutputPathValue}) With {
            .Tag = Nothing,
            .BackColor = Color.FromKnownColor(KnownColor.Control)
        }
        ListView2.Items.Add(it)

        If Seleccionado.IsHighHeel Then
            Label6.Text = "High Heels (" + Seleccionado.HighHeelHeight.ToString("F2") + ")"
            Label6.Visible = True
        Else
            Label6.Text = "High Heels"
            Label6.Visible = False
        End If
        For Each shap In Seleccionado.Shapes
            Dim locals As String = "Yes"
            If shap.IsExternal Then
                If shap.HasExternalSliders Then locals = "No"
                If locals = "No" AndAlso shap.HasLocalSliders Then locals = "Mixed"
            End If
            Dim shapeType As String = If(shap.RelatedNifShape IsNot Nothing, shap.RelatedNifShape.GetType().Name, "—")
            it = New ListViewItem({shap.Nombre, shapeType, locals, String.Join(";", shap.Datafolder)}) With {.Tag = shap}
            If shap.IsExternal Then it.ForeColor = Color.Green
            If shap.IsExternal AndAlso locals <> "No" Then it.BackColor = Color.LightYellow
            ListView2.Items.Add(it)
        Next
        preview_Control.Update_Render(Seleccionado, False, Selected_Combo_Preset, Selected_Combo_Pose, ComboBoxSize.SelectedIndex)
        _LastLeeShapesRequestKey = BuildLeeShapesRequestKey()
    End Sub



    Private Function Determina_Seleccionado_y_CambiaNombres() As SliderSet_Class()
        Dim Selected_source As SliderSet_Class
        Dim Selected_target As SliderSet_Class

        If IsNothing(ListViewSources.FocusedItem) Then
            If ListViewSources.SelectedIndices.Count > 0 Then
                Selected_source = ListViewSources.SelectedItems(0).Tag
            Else
                Selected_source = Nothing
            End If
        Else
            If ListViewSources.FocusedItem.Selected Then
                Selected_source = ListViewSources.FocusedItem.Tag
            Else
                If ListViewSources.SelectedIndices.Count > 0 Then
                    Selected_source = ListViewSources.SelectedItems(0).Tag
                Else
                    Selected_source = Nothing
                End If
            End If
        End If

        If IsNothing(ListViewTargets.FocusedItem) Then
            If ListViewTargets.SelectedIndices.Count > 0 Then
                Selected_target = ListViewTargets.SelectedItems(0).Tag
            Else
                Selected_target = Nothing
            End If
        Else
            If ListViewTargets.FocusedItem.Selected Then
                Selected_target = ListViewTargets.FocusedItem.Tag
            Else
                If ListViewTargets.SelectedIndices.Count > 0 Then
                    Selected_target = ListViewTargets.SelectedItems(0).Tag
                Else
                    Selected_target = Nothing
                End If
            End If
        End If

        If IsNothing(Selected_source) Then
            TextBox_SourceName.Text = "(None)"
        Else
            TextBox_SourceName.Text = Calcula_nombre(Selected_source)
        End If
        If IsNothing(Selected_target) Then
            TextBox_TargetName.Text = "(None)"
        Else
            TextBox_TargetName.Text = Selected_target.Nombre
        End If
        Return {Selected_source, Selected_target}
    End Function
    Private Function Calcula_nombre(Sliderset_Source As SliderSet_Class) As String
        If IsNothing(Sliderset_Source) OrElse IsNothing(ComboboxPacks.SelectedItem) Then
            Return "ERROR"
        End If

        Dim nombre As String = Sliderset_Source.Nombre
        nombre = nombre.Replace("_DonEb14n", "")
        nombre = nombre.Replace("Wardrobe ", "")
        nombre = nombre.Replace("Closet 1_", "Jinga Closet 1 ")
        nombre = nombre.Replace("Closet 2_", "Jinga Closet 2 ")
        nombre = nombre.Replace("Closet 3_", "Jinga Closet 3 ")
        nombre = nombre.Replace("Tough Girl", "Vtaw Tough Girl")
        nombre = nombre.Replace("Jinga_", "Jinga ")
        nombre = nombre.Replace("Shino_", "Shino ")
        nombre = nombre.Replace("COCO-", "COCO ")
        nombre = nombre.Replace("COCO -", "COCO ")
        nombre = nombre.Replace("CBBE Automatron - ", "")
        nombre = nombre.Replace("CBBE Creation Club - ", "")
        nombre = nombre.Replace("CBBE Far Harbor - ", "")
        nombre = nombre.Replace("CBBE Nuka World - ", "")
        nombre = nombre.Replace("CBBE Vanilla - ", "")

        If Sliderset_Source.ParentOSP.IsManoloPack AndAlso nombre.StartsWith(Sliderset_Source.ParentOSP.Nombre + " ", StringComparison.OrdinalIgnoreCase) Then
            nombre = nombre.Remove(0, (Sliderset_Source.ParentOSP.Nombre + " ").Length)
        End If

        Return nombre
    End Function

    Private Sub MovetoDiscardedButton_Click(sender As Object, e As EventArgs) Handles MovetoDiscardedButton.Click
        Empieza_Procesos(ListViewSources.SelectedItems.Count)
        If MsgBox("Are you sure you want to move " + ListViewSources.SelectedIndices.Count.ToString + " items to the discarded category?", vbYesNo, "Confirm") = MsgBoxResult.No Then
            Termina_Procesos()
            Exit Sub
        End If
        Dim cur = ListViewSources.SelectedIndices(0)
        ' ⛔ TRY DE RESPALDO EN EL HANDLER. Un `Handles` sin Try es la puerta directa a
        ' MyApplication_UnhandledException, que cierra la app (ExitApplication = True). El Try por ítem
        ' de Mueve_Singles ya cubre lo conocido; esto cubre lo que todavía no.
        Try
            For Each ind As ListViewItem In ListViewSources.SelectedItems
                Mueve_Singles(ind, Directorios.SliderSets_Discarded, True)
            Next
            If cur <= ListViewSources.Items.Count - 1 Then ListViewSources.Items(cur).Selected = True Else If ListViewSources.Items.Count > 0 Then ListViewSources.Items(0).Selected = True
        Catch ex As Exception
            AnotarErrorDeLote("Move to discarded", ex)
        End Try
        Termina_Procesos()
    End Sub
    Private Sub MoveToProcessedButton_Click(sender As Object, e As EventArgs) Handles MoveToProcessedButton.Click
        Empieza_Procesos(ListViewSources.SelectedItems.Count)
        If MsgBox("Are you sure you want to move " + ListViewSources.SelectedIndices.Count.ToString + " items to the processed category?", vbYesNo, "Confirm") = MsgBoxResult.No Then
            Termina_Procesos()
            Exit Sub
        End If
        Dim cur = ListViewSources.SelectedIndices(0)
        ' Try de respaldo en el handler: ver MovetoDiscardedButton_Click.
        Try
            For Each ind As ListViewItem In ListViewSources.SelectedItems
                Mueve_Singles(ind, Directorios.SliderSets_Processed, True)
            Next
            If cur <= ListViewSources.Items.Count - 1 Then ListViewSources.Items(cur).Selected = True Else If ListViewSources.Items.Count > 0 Then ListViewSources.Items(0).Selected = True
        Catch ex As Exception
            AnotarErrorDeLote("Move to processed", ex)
        End Try
        Termina_Procesos()
    End Sub

    Private Sub CopytoPackButton_Click(sender As Object, e As EventArgs) Handles CopytoPackButton.Click
        Empieza_Procesos(ListViewSources.SelectedItems.Count)

        If MsgBox("Are you sure you want to add " + ListViewSources.SelectedIndices.Count.ToString + " items to category " + ComboboxPacks.Items(ComboboxPacks.SelectedIndex).ToString + "?", vbYesNo, "Confirm") = MsgBoxResult.No Then
            Termina_Procesos()
            Exit Sub
        End If
        ' Try de respaldo en el handler: ver MovetoDiscardedButton_Click. Éste es el camino donde la
        ' cadena de cierre estaba MEDIDA: textura suelta de 0 bytes ⇒ VolcarEncima ⇒ CommitTextureJobs
        ' (sin Try) ⇒ Clone_Materials_For_Project (sin Try) ⇒ Procesa_Singles ⇒ acá ⇒ app cerrada.
        Try
            Dim Selected_Pack As OSP_Project_Class = ComboboxPacks.SelectedItem
            Procesa_Singles(Selected_Pack, Selected_Pack.Filename)
        Catch ex As Exception
            AnotarErrorDeLote("Copy to pack", ex)
        End Try
        Termina_Procesos()
    End Sub
    Private Sub MergeButton_Click(sender As Object, e As EventArgs) Handles MergeButton.Click
        Empieza_Procesos(ListViewSources.SelectedItems.Count)
        ' ⛔⛔ LA PAUSA SE PRENDÍA ANTES DEL MsgBox Y EL `= False` ESTABA DESPUÉS DEL `Exit Sub`. Si el
        ' usuario contestaba "No", quedaba encendida PARA TODA LA SESIÓN: `OSP_Clases` deja de evictar
        ' (`While LoadedShapeDataSlots.Count > Default_Memory`, con Default_Memory = 3), así que cada
        ' sliderset que el usuario navegara después quedaba residente con su NIF y su OSD. Síntoma
        ' diferido y a mil clicks de la causa — el peor modo de falla justo para los equipos de 8 GB.
        ' Va en Try/Finally: además del "No", cualquier excepción de Merge_Singles la dejaba prendida.
        Dim prevPausa = OSP_Project_Class.Default_Memory_Pause
        OSP_Project_Class.Default_Memory_Pause = True
        Try
            If MsgBox("Are you sure you want to merge " + ListViewSources.SelectedIndices.Count.ToString + " items into category " + ComboboxPacks.Items(ComboboxPacks.SelectedIndex).ToString + "?", vbYesNo, "Confirm") = MsgBoxResult.No Then
                Termina_Procesos()
                Exit Sub
            End If
            ' ⛔ El Try de afuera es `Try/Finally` SIN Catch: restauraba la pausa de eviction y RELANZABA,
            ' o sea que la excepción seguía llegando a MyApplication_UnhandledException y cerrando la app.
            ' Este Catch es el respaldo del handler (ver MovetoDiscardedButton_Click).
            Try
                Dim Selected_Pack As OSP_Project_Class = ComboboxPacks.SelectedItem
                Merge_Singles(Selected_Pack, Selected_Pack.Filename)
            Catch ex As Exception
                AnotarErrorDeLote("Merge", ex)
            End Try
            Termina_Procesos()
        Finally
            ' Se devuelve el valor PREVIO, no False: este camino puede correr anidado dentro de otro bulk
            ' que pausó la eviction a propósito, y ahí un False duro la reactivaría en el medio.
            OSP_Project_Class.Default_Memory_Pause = prevPausa
        End Try
    End Sub
    ''' <summary>A line of the «Delete» question per selected project with a folder of materials of its own (PrecombinedProject): they are kept, because the NIF it built, and the project
    ''' under its new name when it was renamed, go on using them.</summary>
    Private Shared Function MaterialesQueQuedan(lista As System.Windows.Forms.ListView) As String
        Dim quedan = lista.SelectedItems.Cast(Of ListViewItem)().Select(Function(it) DirectCast(it.Tag, SliderSet_Class).Nombre).
            Where(Function(n) Not String.IsNullOrWhiteSpace(n) AndAlso IO.Directory.Exists(IO.Path.Combine(Directorios.Fallout4data, "Materials", n)))
        Return String.Concat(quedan.Select(Function(n) vbCrLf & $"Materials kept: Materials\{n}."))
    End Function

    Private Sub ButtonDelete_Click_1(sender As Object, e As EventArgs) Handles ButtonDelete.Click
        Empieza_Procesos(ListViewTargets.SelectedItems.Count * 2)
        If MsgBox("Are you sure you want to delete " + ListViewTargets.SelectedIndices.Count.ToString + " items?" + MaterialesQueQuedan(ListViewTargets), vbCritical + vbOKCancel, "Confirm") = MsgBoxResult.Ok Then
            Dim toremove(ListViewTargets.SelectedItems.Count - 1) As ListViewItem
            ListViewTargets.SelectedItems.CopyTo(toremove, 0)
            For Each it In toremove
                Dim sliderset_target As SliderSet_Class = it.Tag
                ProgressBar1.Value += 1
                sliderset_target.ParentOSP.RemoveProject(sliderset_target)
                ListViewTargets.Items.Remove(it)
                If sliderset_target.ParentOSP.SliderSets.Count = 0 Then Remove_Empty_Pack(sliderset_target)
            Next
            RequestLeeShapes(True)
        End If
        Termina_Procesos()

    End Sub
    Private Sub Remove_Empty_Pack(sliderset_target As SliderSet_Class)
        If MsgBox("The pack is empty, do you want to delete it?", vbYesNo, "Delete pack") = MsgBoxResult.Yes Then
            IO.File.Delete(sliderset_target.ParentOSP.Filename)
            Dim oldselected As OSP_Project_Class = Nothing
            If Not IsNothing(ComboboxPacks.SelectedItem) Then oldselected = ComboboxPacks.SelectedItem
            ComboboxPacks.Items.Remove(sliderset_target.ParentOSP)
            If ComboboxPacks.Items.Count = 0 Then Create_Default_Pack()
            If sliderset_target.ParentOSP Is oldselected Then ComboboxPacks.SelectedIndex = 0
        End If
    End Sub
    Private Sub EditButton_Click(sender As Object, e As EventArgs) Handles EditButton.Click
        If ListViewSources.FocusedItem Is Nothing Then Exit Sub
        Dim Selected_Source As SliderSet_Class = ListViewSources.FocusedItem.Tag
        StartExternalEditSession(Selected_Source, False)
    End Sub
    Private Sub EditTargetButto_Click(sender As Object, e As EventArgs) Handles EditTargetButton.Click
        If ListViewTargets.SelectedItems.Count = 0 Then Exit Sub
        Dim sliderset_target As SliderSet_Class = ListViewTargets.SelectedItems(0).Tag
        StartExternalEditSession(sliderset_target, True)
    End Sub

    Private _Procesando As Boolean = False
    Private _ExternalEditActive As Boolean = False
    Private _ExternalEditSlider As SliderSet_Class = Nothing
    Private _ExternalEditFromTarget As Boolean = False
    Private _ExternalEditProcess As Process = Nothing
    Private _ExternalEditLastOspWrite As Date = Date.MinValue
    Private _ExternalEditReloading As Boolean = False
    Private WithEvents ExternalEditTimer As New Timer With {.Interval = 700}

    ''' <summary>Los errores de los ítems de UN lote, para mostrarlos JUNTOS al final.
    ''' <para>⛔ POR QUÉ EXISTE. Los caminos de lote (`Procesa_Singles`, `Merge_Singles`, `Merge_Part`,
    ''' los dos "move to…") heredaron la semántica de "un archivo por acción del usuario": el primer
    ''' fallo cortaba la tanda entera, y como los `Handles` no tienen Try la excepción llegaba a
    ''' `MyApplication_UnhandledException`, que cierra la app con `ExitApplication = True`. Un `.osp`
    ''' tomado por BodySlide, una textura suelta de 0 bytes o un respaldo que no se pudo tomar
    ''' (`GuardarConCopia` con OneDrive deshidratado — "SIN RED NO SE TRUNCA") se llevaban puestos los
    ''' 49 ítems restantes Y la aplicación.</para>
    ''' <para>⛔ NADA DE CATCH MUDO: cada error entra CON el mensaje de su excepción. Un ítem que falló
    ''' tampoco se saca de la lista, así que el usuario ve qué quedó pendiente.</para></summary>
    Private ReadOnly _ErroresDeLote As New List(Of String)

    ''' <summary>Anota el fallo de UN ítem y deja seguir al lote. El texto sale una sola vez, en
    ''' <see cref="Termina_Procesos"/>.</summary>
    Private Sub AnotarErrorDeLote(nombre As String, ex As Exception)
        Dim quien = If(String.IsNullOrWhiteSpace(nombre), "(unnamed project)", nombre)
        _ErroresDeLote.Add(quien & ": " & If(ex Is Nothing, "unknown error", ex.Message))
    End Sub

    Private Sub Empieza_Procesos(cantidad As Integer)
        Try
            ' El lote arranca limpio: lo que quedó de la tanda anterior ya se mostró en su
            ' Termina_Procesos.
            _ErroresDeLote.Clear()
            Cursor.Current = Cursors.WaitCursor
            Me.Enabled = False
            _Procesando = True
            ProgressBar1.Value = 0
            ProgressBar1.Maximum = cantidad
            ProgressBar1.Value = 0
            Habilita_deshabilita()
        Catch ex As Exception
#If DEBUG Then
            Debugger.Break()
#End If
        End Try

    End Sub
    Private Sub Termina_Procesos()
        Me.Enabled = True
        ProgressBar1.Value = 0
        ProgressBar1.Maximum = 100000
        ProgressBar1.Value = 0
        _Procesando = False
        Cursor.Current = Cursors.Default
        RequestLeeShapes()
        Habilita_deshabilita()
        _LastLeeShapesRequestKey = ""
        ' El punto ÚNICO donde se cuentan los fallos del lote. Va al final y después de reactivar el
        ' form: un modal con el form deshabilitado deja la ventana muerta detrás del cartel.
        If _ErroresDeLote.Count > 0 Then
            Dim texto = String.Join(vbCrLf, _ErroresDeLote)
            _ErroresDeLote.Clear()
            MsgBox("Some items could not be processed and were left in place:" & vbCrLf & vbCrLf & texto,
                   vbExclamation Or vbOKOnly, "Batch")
        End If
    End Sub
    Private Sub Procesa_Singles(Pack As OSP_Project_Class, Filename As String)
        Dim Nombre As String
        Dim resultado As SliderSet_Class
        Dim fullpack As Boolean = Full_packs_Selected()
        Dim varios As Boolean = (ListViewSources.SelectedIndices.Count > 1)
        Dim batchContext = ProjectLoadContext.CreateCollectOnly(False)
        For Each ind As ListViewItem In ListViewSources.SelectedItems
            ProgressBar1.Value += 1
            If Not varios Then Nombre = TextBox_SourceName.Text Else Nombre = Calcula_nombre(ind.Tag)
            ' ⛔⛔ TRY POR ÍTEM. Ver _ErroresDeLote: sin esto, una textura suelta de 0 bytes
            ' (VolcarEncima ⇒ InvalidDataException, sin Try en CommitTextureJobs ni en
            ' Clone_Materials_For_Project) o un respaldo que no se pudo tomar (GuardarConCopia,
            ' "SIN RED NO SE TRUNCA") subía hasta el `Handles` de CopytoPackButton_Click —que no tiene
            ' Try— y de ahí a MyApplication_UnhandledException, que CIERRA LA APP. El resto de la tanda
            ' no se procesaba y el usuario no sabía qué había quedado a medias.
            Try
                resultado = Pack.Agrega_Proyecto(ind.Tag, Nombre, Filename, Exclude_Reference_Checkbox.Checked, Ovewrite_DataFiles.Checked, PhysicsCheckbox.Checked, OutputDirChangeCheck.Checked, batchContext)
                If Not IsNothing(resultado) Then
                    ' `elLlamadorGuardaElPack:=True`: Agrega_Proyecto ya hizo Save_Pack_As unas líneas
                    ' arriba. Ver el docstring de Clone_Materials_For_Project.
                    If CloneMaterialsCheck.Checked Then Clone_Materials_class.Clone_Materials_For_Project(resultado, Ovewrite_DataFiles.Checked, batchContext, elLlamadorGuardaElPack:=True)
                    If Auto_Move_Check.Checked Then Mueve_Singles(ind, Directorios.SliderSets_Processed, fullpack)
                End If
            Catch ex As Exception
                AnotarErrorDeLote(Nombre, ex)
            End Try
        Next
        FlushBatchLoadContext(batchContext)
        Lee_Listbox_Targets()
    End Sub
    Private Sub Rename_Clone_Target(original As SliderSet_Class, pack As OSP_Project_Class, Nombre As String, DeleteAfter As Boolean)
        Dim resultado As SliderSet_Class
        ProgressBar1.Value += 1
        resultado = pack.Agrega_Proyecto(original, Nombre, pack.Filename, False, False, True, False)
        If Not IsNothing(resultado) Then
            If DeleteAfter Then pack.RemoveProject(original)
            Lee_Listbox_Targets()
        End If
    End Sub
    Private Sub Extract_Target(Source As SliderSet_Class, pack As OSP_Project_Class, Nombre As String)
        Dim resultado As SliderSet_Class
        Dim Origen As SliderSet_Class = Source
        resultado = pack.Agrega_Proyecto(Origen, Nombre, pack.Filename, False, False, True, False)
    End Sub

    Private Sub Merge_Singles(Pack As OSP_Project_Class, Filename As String)
        Dim Nombre As String = TextBox_SourceName.Text
        Dim fullpack As Boolean = Full_packs_Selected()
        ProgressBar1.Value += 1
        Dim mover As ListViewItem = ListViewSources.SelectedItems(0)
        Dim batchContext = ProjectLoadContext.CreateCollectOnly(False)
        ' Try por ítem, misma ley que Procesa_Singles (ver _ErroresDeLote). Acá el "ítem" es el proyecto
        ' madre: si su alta falla, no hay nada en qué mergear y el lote se reporta entero al final.
        Try
            Dim Proyecto_Madre As SliderSet_Class = Pack.Agrega_Proyecto(ListViewSources.SelectedItems(0).Tag, Nombre, Filename, Exclude_Reference_Checkbox.Checked, Ovewrite_DataFiles.Checked, PhysicsCheckbox.Checked, OutputDirChangeCheck.Checked, batchContext)
            If Not IsNothing(Proyecto_Madre) Then
                Merge_Part(Proyecto_Madre, mover, Auto_Move_Check.Checked, batchContext)
                ' Agrega_Proyecto ya guardó el pack (ver Clone_Materials_For_Project).
                If CloneMaterialsCheck.Checked Then Clone_Materials_class.Clone_Materials_For_Project(Proyecto_Madre, Ovewrite_DataFiles.Checked, batchContext, elLlamadorGuardaElPack:=True)
                If Auto_Move_Check.Checked Then Mueve_Singles(mover, Directorios.SliderSets_Processed, fullpack)
            End If
        Catch ex As Exception
            AnotarErrorDeLote(Nombre, ex)
        End Try
        FlushBatchLoadContext(batchContext)
        Lee_Listbox_Targets()
    End Sub
    Private Sub Merge_Part(Proyecto_Madre As SliderSet_Class, Movido As ListViewItem, Mueve As Boolean, Optional context As ProjectLoadContext = Nothing)
        Dim resultado As SliderSet_Class
        For Each ind As ListViewItem In ListViewSources.SelectedItems
            If IsNothing(Movido) OrElse (ind Is Movido) = False Then
                ProgressBar1.Value += 1
                ' Try por ítem, misma ley que Procesa_Singles (ver _ErroresDeLote).
                Try
                    resultado = OSP_Project_Class.Merge_Proyecto(Proyecto_Madre, ind.Tag, Exclude_Reference_Checkbox.Checked, PhysicsCheckbox.Checked, context)
                    If Not IsNothing(resultado) AndAlso Mueve Then Mueve_Singles(ind, Directorios.SliderSets_Processed, False)
                Catch ex As Exception
                    AnotarErrorDeLote(TryCast(ind.Tag, SliderSet_Class)?.Nombre, ex)
                End Try
            End If
        Next

    End Sub

    Private Enum CloneRepairPromptResult
        RepairOne
        SkipOne
        RepairAll
        SkipAll
    End Enum

    Private Enum CloneRepairBatchMode
        AskEach
        RepairAll
        SkipAll
    End Enum

    ''' <summary>
    ''' Context para BULK loads (Lee_Listbox full reload, Refresh_OSP_Files_From_Disk).
    ''' Habilita la detección de "clone materials pending" cuando Deep+Clone están activos,
    ''' para que al final del bulk se pueda mostrar el prompt de reparación.
    ''' </summary>
    Private Shared Function CreateCollectLoadContext(deepAnalyze As Boolean, cloneMaterialsEnabled As Boolean) As ProjectLoadContext
        Return ProjectLoadContext.CreateCollectOnly(deepAnalyze AndAlso cloneMaterialsEnabled)
    End Function

    ''' <summary>
    ''' Context para reloads de un solo sliderset/pack (post-save, post-merge, refresh puntual).
    ''' NUNCA dispara la detección de clone materials pending — esa revisión se hace solo
    ''' en los bulk loads. Evita que se abra el prompt de reparación cada vez que se graba un NIF.
    ''' </summary>
    Private Shared Function CreateSingleReloadContext() As ProjectLoadContext
        Return ProjectLoadContext.CreateCollectOnly(False)
    End Function

    ' Muestra un batch de issues acumulados durante un flujo loop (Procesa_Singles,
    ' Merge_Singles, merge targets, etc.) en un solo dialog agregado.
    Private Sub FlushBatchLoadContext(context As ProjectLoadContext)
        If IsNothing(context) OrElse IsNothing(context.Issues) OrElse context.Issues.Count = 0 Then Exit Sub
        ShowLoadIssuesDialog(context.Issues)
    End Sub

    Private Function DrainCollectedLoadIssues(osps As IEnumerable(Of OSP_Project_Class)) As List(Of ProjectLoadIssue)
        Dim drained As New List(Of ProjectLoadIssue)
        If IsNothing(osps) Then Return drained

        Dim seen As New HashSet(Of String)(StringComparer.Ordinal)
        For Each osp In osps.Where(Function(item) item IsNot Nothing)
            If IsNothing(osp.LastLoadIssues) Then Continue For

            For Each issue In osp.LastLoadIssues
                If IsNothing(issue) Then Continue For
                If seen.Add(issue.IssueKey) Then drained.Add(issue)
            Next

            osp.LastLoadIssues.Clear()
        Next

        Return drained.
            OrderBy(Function(issue) (issue.PackName & issue.OspFile).ToUpperInvariant()).
            ThenBy(Function(issue) issue.ProjectName.ToUpperInvariant()).
            ThenBy(Function(issue) CInt(issue.Kind)).
            ToList()
    End Function

    Private Function DescribeLoadIssue(issue As ProjectLoadIssue) As String
        If IsNothing(issue) Then Return ""

        Select Case issue.Kind
            Case ProjectLoadIssueKind.OspReadError
                Return "OSP: " & issue.OspFile & " - " & issue.Message
            Case Else
                Dim scope = (issue.PackName & " / " & issue.ProjectName).Trim(" "c, "/"c)
                If String.IsNullOrWhiteSpace(scope) Then scope = issue.OspFile
                Return scope & ": " & issue.Message
        End Select
    End Function

    Private Function BuildLoadIssuesSummary(issues As IEnumerable(Of ProjectLoadIssue)) As String
        Dim list = issues.Where(Function(issue) Not IsNothing(issue)).ToList()
        If list.Count = 0 Then Return ""

        Dim lines As New List(Of String) From {
            $"Found {list.Count} load issue(s)."
        }

        For Each issue In list.Take(20)
            lines.Add(DescribeLoadIssue(issue))
        Next

        If list.Count > 20 Then
            lines.Add($"... and {list.Count - 20} more.")
        End If

        Return String.Join(vbCrLf, lines)
    End Function

    Private Shared Function LoadIssueKindCaption(kind As ProjectLoadIssueKind) As String
        Select Case kind
            Case ProjectLoadIssueKind.OspReadError
                Return "OSP file read errors"
            Case ProjectLoadIssueKind.ProjectValidationError
                Return "Project validation errors"
            Case ProjectLoadIssueKind.ShapeDataReadError
                Return "Shape data read errors (NIF / OSD)"
            Case ProjectLoadIssueKind.CloneMaterialSourceMissing
                Return "Clone material source missing"
            Case ProjectLoadIssueKind.CloneMaterialPending
                Return "Clone material pending"
            Case ProjectLoadIssueKind.PhysicsXmlNotRenamed
                Return "Physics not updated after renaming a shape"
            Case ProjectLoadIssueKind.MaterialSavedWithEngineDefaults
                Return "Materials saved with the engine's defaults"
            Case Else
                Return kind.ToString()
        End Select
    End Function

    Private Sub ShowLoadIssuesDialog(issues As IReadOnlyList(Of ProjectLoadIssue))
        If IsNothing(issues) OrElse issues.Count = 0 Then Exit Sub

        Using frm As New IconFormBase With {
            .Text = "Load issues",
            .StartPosition = FormStartPosition.CenterParent,
            .FormBorderStyle = FormBorderStyle.Sizable,
            .ShowInTaskbar = False,
            .MinimizeBox = False,
            .MaximizeBox = True,
            .ClientSize = New Size(780, 520),
            .MinimumSize = New Size(520, 320),
            .Font = Me.Font,
            .BackColor = SystemColors.Control
        }
            Dim root As New TableLayoutPanel With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 1,
                .RowCount = 3,
                .Padding = New Padding(16),
                .BackColor = SystemColors.Control
            }
            root.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            root.RowStyles.Add(New RowStyle(SizeType.AutoSize))

            Dim boldFont As New Font(Me.Font, FontStyle.Bold)
            Dim headerFont As New Font(Me.Font.FontFamily, Me.Font.Size + 1, FontStyle.Bold)

            ' ── Header ──
            Dim lblHeader As New Label With {
                .Text = $"Found {issues.Count} load issue(s) during bulk load.",
                .Font = headerFont,
                .AutoSize = True,
                .Margin = New Padding(0, 0, 0, 12)
            }

            ' ── Body: panel scrollable con secciones por tipo ──
            Dim body As New Panel With {
                .Dock = DockStyle.Fill,
                .AutoScroll = True,
                .BorderStyle = BorderStyle.FixedSingle,
                .BackColor = SystemColors.Window,
                .Padding = New Padding(12)
            }

            Dim bodyInner As New FlowLayoutPanel With {
                .Dock = DockStyle.Top,
                .FlowDirection = FlowDirection.TopDown,
                .WrapContents = False,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .BackColor = SystemColors.Window,
                .Width = body.ClientSize.Width - 24
            }

            ' Asegurar que el panel interno se expanda en ancho con el form
            AddHandler body.Resize, Sub() bodyInner.Width = body.ClientSize.Width - 24

            ' Orden fijo de secciones para consistencia visual
            Dim orderedKinds As ProjectLoadIssueKind() = {
                ProjectLoadIssueKind.OspReadError,
                ProjectLoadIssueKind.ProjectValidationError,
                ProjectLoadIssueKind.ShapeDataReadError,
                ProjectLoadIssueKind.CloneMaterialSourceMissing,
                ProjectLoadIssueKind.CloneMaterialPending,
                ProjectLoadIssueKind.PhysicsXmlNotRenamed,
                ProjectLoadIssueKind.MaterialSavedWithEngineDefaults
            }

            Dim grouped = issues.GroupBy(Function(iss) iss.Kind).ToDictionary(Function(g) g.Key, Function(g) g.ToList())

            Dim firstSection As Boolean = True
            For Each kind In orderedKinds
                Dim group As List(Of ProjectLoadIssue) = Nothing
                If Not grouped.TryGetValue(kind, group) Then Continue For
                If group.Count = 0 Then Continue For

                If Not firstSection Then
                    bodyInner.Controls.Add(New Label With {
                        .Text = "",
                        .AutoSize = True,
                        .Margin = New Padding(0, 10, 0, 0)
                    })
                End If
                firstSection = False

                Dim lblSection As New Label With {
                    .Text = $"{LoadIssueKindCaption(kind)} ({group.Count}):",
                    .Font = boldFont,
                    .AutoSize = True,
                    .Margin = New Padding(0, 0, 0, 4)
                }
                bodyInner.Controls.Add(lblSection)

                For Each issue In group
                    Dim scope As String
                    If kind = ProjectLoadIssueKind.OspReadError Then
                        scope = If(String.IsNullOrWhiteSpace(issue.OspFile), "(unknown)", IO.Path.GetFileName(issue.OspFile))
                    Else
                        Dim packName = If(String.IsNullOrWhiteSpace(issue.PackName), "(unknown)", issue.PackName)
                        Dim projectName = If(String.IsNullOrWhiteSpace(issue.ProjectName), "(unknown)", issue.ProjectName)
                        scope = packName & " / " & projectName
                    End If

                    Dim lblScope As New Label With {
                        .Text = "    " & scope,
                        .AutoSize = True,
                        .Margin = New Padding(0, 1, 0, 0),
                        .Font = boldFont
                    }
                    bodyInner.Controls.Add(lblScope)

                    Dim msg = If(String.IsNullOrWhiteSpace(issue.Message), "(no details)", issue.Message)
                    Dim lblMsg As New Label With {
                        .Text = "        " & msg,
                        .AutoSize = True,
                        .Margin = New Padding(0, 0, 0, 2),
                        .ForeColor = Color.FromArgb(80, 80, 80)
                    }
                    bodyInner.Controls.Add(lblMsg)

                    If issue.ShapeNames.Count > 0 Then
                        Dim lblShapes As New Label With {
                            .Text = "        Shapes: " & String.Join(", ", issue.ShapeNames),
                            .AutoSize = True,
                            .Margin = New Padding(0, 0, 0, 1),
                            .ForeColor = Color.FromArgb(80, 80, 80)
                        }
                        bodyInner.Controls.Add(lblShapes)
                    End If

                    If issue.MaterialPaths.Count > 0 Then
                        For Each matPath In issue.MaterialPaths
                            Dim lblPath As New Label With {
                                .Text = "        " & matPath,
                                .AutoSize = True,
                                .Margin = New Padding(0, 0, 0, 1),
                                .ForeColor = Color.FromArgb(80, 80, 80)
                            }
                            bodyInner.Controls.Add(lblPath)
                        Next
                    End If
                Next
            Next

            body.Controls.Add(bodyInner)

            ' ── Footer: botones ──
            Dim buttons As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .FlowDirection = FlowDirection.RightToLeft,
                .WrapContents = False,
                .AutoSize = True,
                .Margin = New Padding(0, 12, 0, 0)
            }

            Dim btnOk As New System.Windows.Forms.Button With {.Text = "OK", .AutoSize = True, .Padding = New Padding(10, 2, 10, 2)}
            AddHandler btnOk.Click, Sub()
                                        frm.DialogResult = DialogResult.OK
                                        frm.Close()
                                    End Sub

            Dim btnCopy As New System.Windows.Forms.Button With {.Text = "Copy to clipboard", .AutoSize = True, .Padding = New Padding(10, 2, 10, 2)}
            AddHandler btnCopy.Click, Sub()
                                          Try
                                              Clipboard.SetText(BuildLoadIssuesSummary(issues))
                                          Catch
                                          End Try
                                      End Sub

            buttons.Controls.Add(btnOk)
            buttons.Controls.Add(btnCopy)

            frm.AcceptButton = btnOk

            root.Controls.Add(lblHeader, 0, 0)
            root.Controls.Add(body, 0, 1)
            root.Controls.Add(buttons, 0, 2)
            frm.Controls.Add(root)

            frm.ShowDialog(Me)
        End Using
    End Sub

    Private Function ShowCloneRepairPrompt(issue As ProjectLoadIssue) As CloneRepairPromptResult
        Dim result As CloneRepairPromptResult = CloneRepairPromptResult.SkipOne

        Using frm As New Form With {
            .Text = "Repair clone materials",
            .StartPosition = FormStartPosition.CenterParent,
            .FormBorderStyle = FormBorderStyle.FixedDialog,
            .ShowInTaskbar = False,
            .MinimizeBox = False,
            .MaximizeBox = False,
            .ClientSize = New Size(720, 460),
            .Font = Me.Font,
            .BackColor = SystemColors.Control
        }
            Dim root As New TableLayoutPanel With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 1,
                .RowCount = 3,
                .Padding = New Padding(16),
                .BackColor = SystemColors.Control
            }
            root.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
            root.RowStyles.Add(New RowStyle(SizeType.AutoSize))

            ' ── Header: Pack + Project en grid 2×2 ──
            Dim header As New TableLayoutPanel With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 2,
                .RowCount = 2,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .Margin = New Padding(0, 0, 0, 12)
            }
            header.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
            header.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
            header.RowStyles.Add(New RowStyle(SizeType.AutoSize))
            header.RowStyles.Add(New RowStyle(SizeType.AutoSize))

            Dim boldFont As New Font(Me.Font, FontStyle.Bold)

            Dim lblPackCaption As New Label With {
                .Text = "Pack:",
                .Font = boldFont,
                .AutoSize = True,
                .Margin = New Padding(0, 2, 8, 2),
                .TextAlign = ContentAlignment.MiddleLeft
            }
            Dim lblPackValue As New Label With {
                .Text = If(String.IsNullOrWhiteSpace(issue.PackName), "(unknown)", issue.PackName),
                .AutoSize = True,
                .Margin = New Padding(0, 2, 0, 2),
                .TextAlign = ContentAlignment.MiddleLeft
            }

            Dim lblProjectCaption As New Label With {
                .Text = "Project:",
                .Font = boldFont,
                .AutoSize = True,
                .Margin = New Padding(0, 2, 8, 2),
                .TextAlign = ContentAlignment.MiddleLeft
            }
            Dim lblProjectValue As New Label With {
                .Text = If(String.IsNullOrWhiteSpace(issue.ProjectName), "(unknown)", issue.ProjectName),
                .AutoSize = True,
                .Margin = New Padding(0, 2, 0, 2),
                .TextAlign = ContentAlignment.MiddleLeft
            }

            header.Controls.Add(lblPackCaption, 0, 0)
            header.Controls.Add(lblPackValue, 1, 0)
            header.Controls.Add(lblProjectCaption, 0, 1)
            header.Controls.Add(lblProjectValue, 1, 1)

            ' ── Body: Shapes + Material paths en panel scrollable con labels ──
            Dim body As New Panel With {
                .Dock = DockStyle.Fill,
                .AutoScroll = True,
                .BorderStyle = BorderStyle.FixedSingle,
                .BackColor = SystemColors.Window,
                .Padding = New Padding(12)
            }

            Dim bodyInner As New FlowLayoutPanel With {
                .Dock = DockStyle.Top,
                .FlowDirection = FlowDirection.TopDown,
                .WrapContents = False,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .BackColor = SystemColors.Window
            }

            Dim lblShapesHeader As New Label With {
                .Text = $"Shapes needing clone repair ({issue.ShapeNames.Count}):",
                .Font = boldFont,
                .AutoSize = True,
                .Margin = New Padding(0, 0, 0, 4)
            }
            bodyInner.Controls.Add(lblShapesHeader)

            For Each shapeName In issue.ShapeNames
                Dim lbl As New Label With {
                    .Text = "    " & shapeName,
                    .AutoSize = True,
                    .Margin = New Padding(0, 1, 0, 1)
                }
                bodyInner.Controls.Add(lbl)
            Next

            Dim spacer As New Label With {
                .Text = "",
                .AutoSize = True,
                .Margin = New Padding(0, 8, 0, 0)
            }
            bodyInner.Controls.Add(spacer)

            Dim lblMatsHeader As New Label With {
                .Text = $"Source material paths ({issue.MaterialPaths.Count}):",
                .Font = boldFont,
                .AutoSize = True,
                .Margin = New Padding(0, 0, 0, 4)
            }
            bodyInner.Controls.Add(lblMatsHeader)

            For Each matPath In issue.MaterialPaths
                Dim lbl As New Label With {
                    .Text = "    " & matPath,
                    .AutoSize = True,
                    .Margin = New Padding(0, 1, 0, 1),
                    .ForeColor = Color.FromArgb(60, 60, 60)
                }
                bodyInner.Controls.Add(lbl)
            Next

            body.Controls.Add(bodyInner)

            ' ── Footer: botones ──
            Dim buttons As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .FlowDirection = FlowDirection.RightToLeft,
                .WrapContents = False,
                .AutoSize = True,
                .Margin = New Padding(0, 12, 0, 0)
            }

            Dim btnNoAll As New System.Windows.Forms.Button With {.Text = "No to all", .AutoSize = True, .Padding = New Padding(6, 2, 6, 2)}
            AddHandler btnNoAll.Click, Sub()
                                           result = CloneRepairPromptResult.SkipAll
                                           frm.DialogResult = DialogResult.No
                                           frm.Close()
                                       End Sub

            Dim btnYesAll As New System.Windows.Forms.Button With {.Text = "Yes to all", .AutoSize = True, .Padding = New Padding(6, 2, 6, 2)}
            AddHandler btnYesAll.Click, Sub()
                                            result = CloneRepairPromptResult.RepairAll
                                            frm.DialogResult = DialogResult.Yes
                                            frm.Close()
                                        End Sub

            Dim btnNo As New System.Windows.Forms.Button With {.Text = "No", .AutoSize = True, .Padding = New Padding(6, 2, 6, 2)}
            AddHandler btnNo.Click, Sub()
                                        result = CloneRepairPromptResult.SkipOne
                                        frm.DialogResult = DialogResult.No
                                        frm.Close()
                                    End Sub

            Dim btnYes As New System.Windows.Forms.Button With {.Text = "Yes", .AutoSize = True, .Padding = New Padding(6, 2, 6, 2)}
            AddHandler btnYes.Click, Sub()
                                         result = CloneRepairPromptResult.RepairOne
                                         frm.DialogResult = DialogResult.Yes
                                         frm.Close()
                                     End Sub

            buttons.Controls.Add(btnNoAll)
            buttons.Controls.Add(btnYesAll)
            buttons.Controls.Add(btnNo)
            buttons.Controls.Add(btnYes)

            frm.AcceptButton = btnYes

            root.Controls.Add(header, 0, 0)
            root.Controls.Add(body, 0, 1)
            root.Controls.Add(buttons, 0, 2)
            frm.Controls.Add(root)

            frm.ShowDialog(Me)
        End Using

        Return result
    End Function

    Private Class CloneRepairOutcome
        Public Property Succeeded As Boolean
        Public Property InitialCount As Integer
        Public Property RemainingCount As Integer
        Public Property RemainingDescriptions As New List(Of String)
        Public Property ErrorMessage As String = ""

        Public ReadOnly Property AlreadyResolvedBeforeRepair As Boolean
            Get
                Return Succeeded AndAlso InitialCount = 0
            End Get
        End Property
    End Class

    Private Shared Function DescribeRemainingShape(shap As Shape_class) As String
        If IsNothing(shap) Then Return ""
        Dim shader = shap.RelatedNifShader
        Dim materialName As String = ""
        If Not IsNothing(shader) Then
            Try
                Select Case shader.GetType
                    Case GetType(NiflySharp.Blocks.BSLightingShaderProperty)
                        materialName = CType(shader, NiflySharp.Blocks.BSLightingShaderProperty).Name.String
                    Case GetType(NiflySharp.Blocks.BSEffectShaderProperty)
                        materialName = CType(shader, NiflySharp.Blocks.BSEffectShaderProperty).Name.String
                End Select
            Catch
                materialName = "(unreadable)"
            End Try
        End If
        Return shap.Nombre & " -> " & materialName
    End Function

    Private Function TryRepairCloneIssue(issue As ProjectLoadIssue, overwrite As Boolean) As CloneRepairOutcome
        Dim outcome As New CloneRepairOutcome
        If IsNothing(issue) Then
            outcome.ErrorMessage = "Issue was null."
            Return outcome
        End If

        Dim slider As SliderSet_Class = issue.SourceSlider

        ' Fallback: si la referencia directa está Nothing (por ejemplo porque el OSP
        ' fue reemplazado en memoria tras un refresh), resolver por path/nombre.
        If IsNothing(slider) OrElse IsNothing(slider.ParentOSP) OrElse OSP_Files.Contains(slider.ParentOSP) = False Then
            Dim osp = OSP_Files.FirstOrDefault(Function(candidate)
                                                   If candidate Is issue.SourceOsp Then Return True
                                                   Return String.Equals(candidate.Filename.Correct_Path_Separator, issue.OspFile.Correct_Path_Separator, StringComparison.OrdinalIgnoreCase)
                                               End Function)
            If IsNothing(osp) Then
                outcome.ErrorMessage = "OSP pack not found in memory (looked up by path: " & issue.OspFile & ")."
                Return outcome
            End If

            slider = osp.SliderSets.FirstOrDefault(Function(candidate)
                                                       Return candidate.Nombre.Equals(issue.ProjectName, StringComparison.OrdinalIgnoreCase)
                                                   End Function)
            If IsNothing(slider) Then
                outcome.ErrorMessage = "Sliderset '" & issue.ProjectName & "' not found in pack '" & osp.Nombre & "'."
                Return outcome
            End If
        End If

        Dim previewed = preview_Control?.WM_Last_rendered()
        Dim previewTouched = Object.ReferenceEquals(previewed, slider)

        Try
            Dim silentContext = ProjectLoadContext.CreateSilent()

            If OSP_Project_Class.Load_and_Check_Shapedata(slider, silentContext) = False Then
                outcome.ErrorMessage = "Could not load shapedata before repair."
                Return outcome
            End If

            Dim pending = Clone_Materials_class.GetShapesMissingCloneMaterial(slider)
            outcome.InitialCount = pending.Count
            If pending.Count = 0 Then
                outcome.Succeeded = True
                Return outcome
            End If

            Try
                Clone_Materials_class.Clone_Materials_For_Project(slider, overwrite, silentContext)
            Catch ex As Exception
                outcome.ErrorMessage = "Clone_Materials_For_Project threw: " & ex.Message
                Return outcome
            End Try

            If OSP_Project_Class.Load_and_Check_Shapedata(slider, silentContext) = False Then
                outcome.ErrorMessage = "Could not reload shapedata after repair."
                Return outcome
            End If

            Dim remaining = Clone_Materials_class.GetShapesMissingCloneMaterial(slider)
            outcome.RemainingCount = remaining.Count
            For Each shap In remaining
                outcome.RemainingDescriptions.Add(DescribeRemainingShape(shap))
            Next

            outcome.Succeeded = (remaining.Count = 0)
            Return outcome
        Finally
            If previewTouched AndAlso Not IsNothing(preview_Control) Then
                preview_Control.WM_RequestReload(cleanTextures:=True)   ' the repair may have rewritten texture files this view holds
            End If

            If slider.ShapeDataLoaded Then
                slider.UnloadShapeData(False)
            End If
        End Try
    End Function

    Private Sub ProcessCollectedLoadIssues(osps As IEnumerable(Of OSP_Project_Class), overwrite As Boolean)
        Dim issues = DrainCollectedLoadIssues(osps)
        If issues.Count = 0 Then Exit Sub

        Dim nonCloneIssues = issues.Where(Function(issue) issue.Kind <> ProjectLoadIssueKind.CloneMaterialPending).ToList()
        If nonCloneIssues.Count > 0 Then
            ShowLoadIssuesDialog(nonCloneIssues)
        End If

        If Not CloneMaterialsCheck.Checked OrElse Not CheckBoxFixUncloned.Checked Then Exit Sub

        Dim cloneIssues = issues.Where(Function(issue) issue.Kind = ProjectLoadIssueKind.CloneMaterialPending).ToList()
        If cloneIssues.Count = 0 Then Exit Sub

        Dim batchMode As CloneRepairBatchMode = CloneRepairBatchMode.AskEach
        Dim repaired As New List(Of String)
        Dim alreadyResolved As New List(Of String)
        Dim failed As New List(Of String)

        For Each issue In cloneIssues
            Dim answer As CloneRepairPromptResult

            Select Case batchMode
                Case CloneRepairBatchMode.RepairAll
                    answer = CloneRepairPromptResult.RepairOne
                Case CloneRepairBatchMode.SkipAll
                    answer = CloneRepairPromptResult.SkipOne
                Case Else
                    answer = ShowCloneRepairPrompt(issue)
            End Select

            If answer = CloneRepairPromptResult.SkipAll Then
                batchMode = CloneRepairBatchMode.SkipAll
                Continue For
            End If

            If answer = CloneRepairPromptResult.RepairAll Then
                batchMode = CloneRepairBatchMode.RepairAll
                answer = CloneRepairPromptResult.RepairOne
            End If

            If answer = CloneRepairPromptResult.SkipOne Then Continue For

            Dim label = issue.PackName & " / " & issue.ProjectName
            Dim outcome = TryRepairCloneIssue(issue, overwrite)

            If outcome.AlreadyResolvedBeforeRepair Then
                alreadyResolved.Add(label)
            ElseIf outcome.Succeeded Then
                repaired.Add(label)
            ElseIf outcome.InitialCount > 0 AndAlso outcome.RemainingCount < outcome.InitialCount AndAlso String.IsNullOrEmpty(outcome.ErrorMessage) Then
                ' Parcial: algunos shapes quedaron fuera pero se limpió la mayoría.
                Dim details = $"{label} (partial: {outcome.InitialCount - outcome.RemainingCount}/{outcome.InitialCount} fixed)" & vbCrLf &
                              "Shapes still pending:" & vbCrLf &
                              String.Join(vbCrLf, outcome.RemainingDescriptions)
                failed.Add(details)
            Else
                Dim details As String
                If String.IsNullOrEmpty(outcome.ErrorMessage) = False Then
                    details = $"{label}: {outcome.ErrorMessage}"
                ElseIf outcome.RemainingCount > 0 Then
                    details = $"{label}: {outcome.RemainingCount} shape(s) still pending" & vbCrLf &
                              String.Join(vbCrLf, outcome.RemainingDescriptions)
                Else
                    details = label
                End If
                failed.Add(details)
            End If
        Next

        If repaired.Count > 0 OrElse failed.Count > 0 Then
            RequestLeeShapes(True)
        End If

        If cloneIssues.Count > 1 AndAlso failed.Count = 0 AndAlso (repaired.Count > 0 OrElse alreadyResolved.Count > 0) Then
            MsgBox($"Clone material batch processed {cloneIssues.Count} project(s)." & vbCrLf & vbCrLf &
                   $"Repaired now: {repaired.Count}" & vbCrLf &
                   $"Already resolved by previous repairs in this batch: {alreadyResolved.Count}",
                   vbInformation Or vbOKOnly, "Repair clone materials")
        End If

        If failed.Count > 0 Then
            MsgBox("Clone material repair failed for:" & vbCrLf & vbCrLf &
                   String.Join(vbCrLf & vbCrLf, failed),
                   vbExclamation Or vbOKOnly, "Repair clone materials")
        End If
    End Sub

    Private Sub Mueve_Singles(ind As ListViewItem, Directorio As String, Mueve_Pack As Boolean)
        Dim slidertomove As SliderSet_Class = ind.Tag
        If Mueve_Pack = True OrElse (slidertomove.ParentOSP.IsManoloPack = False AndAlso slidertomove.ParentOSP.SliderSets.Count <= 1) Then
            Dim actual As String = slidertomove.ParentOSP.Filename
            Dim Nuevo As String = IO.Path.Combine(Directorio, slidertomove.ParentOSP.Filename_WithoutPath)
            If IO.Directory.Exists(IO.Path.GetDirectoryName(Nuevo)) = False Then IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(Nuevo))
            If IO.File.Exists(actual) Then
                If IO.File.Exists(Nuevo) Then
                    If MsgBox("Do you want to replace the saved file?", vbOKCancel, "Replace file") <> MsgBoxResult.Ok Then
                        Return
                    End If
                End If
                ' ⛔ El borrado del destino estaba ACÁ AFUERA, antes de este If: si la condición daba
                ' False se borraba el destino y no se movía nada — el .osp de destino desaparecía.
                ' Ahora se copia ENCIMA del destino y recién después se borra el origen: bajo Mod
                ' Organizer eso deja el destino adentro de SU mod (el borrado + move lo mandaba a
                ' `overwrite`), y bajo Vortex no corta el hardlink.
                If slidertomove.ParentOSP.SliderSets.Count = 1 OrElse ListViewSources.SelectedItems.Cast(Of ListViewItem).Where(Function(pf) CType(pf.Tag, SliderSet_Class).ParentOSP Is slidertomove.ParentOSP).Count = 1 Then
                    ' ⛔ EL PROYECTO YA PUEDE ESTAR EN LA CARPETA DE DESTINO. Sin esta guarda,
                    ' `File.Copy(a, a, True)` tira IOException ("being used by another process", medido), y
                    ' como esto cuelga de `MovetoDiscardedButton_Click` / `MoveToProcessedButton_Click`
                    ' —`Handles` SIN Try— la excepción salía del handler y se llevaba puesta la app entera;
                    ' de paso `Termina_Procesos` nunca corría y el lote se cortaba en el primer ítem.
                    ' La comparación es la que YA usa `CommitTextureJobs` para este mismo caso
                    ' (OSP_Clases.vb:1537-1540): `GetFullPath` + `OrdinalIgnoreCase`. `Correct_Path_Separator`
                    ' NO sirve acá: sólo cambia "/" por "\", no resuelve "..", ni el caso, ni una relativa.
                    ' Ya estando en el destino no hay nada que copiar ni que borrar, pero la intención de la
                    ' acción está cumplida: se sigue hasta el `Remove` del ítem, abajo.
                    If Not IO.Path.GetFullPath(actual).Equals(IO.Path.GetFullPath(Nuevo), StringComparison.OrdinalIgnoreCase) Then
                        ' ⛔ NO `IO.File.Copy(..., True)`: CREATE_ALWAYS sobre un destino con el atributo
                        ' OCULTO da ACCESS_DENIED (medido en net8.0.30). Misma ley que el clone de texturas
                        ' y que `EscrituraEnElLugar` (Ba2_Bsa_Library\EscrituraEnElLugar.vb:30-32): se
                        ' sobrescribe EN EL LUGAR, que además es lo que deja el destino adentro de SU mod
                        ' bajo Mod Organizer y no corta el hardlink bajo Vortex.
                        '
                        ' ⛔⛔ `reintentos:=1`, Y EL COMENTARIO QUE HABÍA ACÁ ERA FALSO. Decía "acá SÍ van
                        ' los reintentos de fábrica: es un archivo por acción del usuario". No lo es:
                        ' `Mueve_Singles` se llama DENTRO DE UN BUCLE desde CINCO sitios
                        ' (MovetoDiscardedButton_Click, MoveToProcessedButton_Click, Procesa_Singles,
                        ' Merge_Singles y Merge_Part), siempre sobre `ListViewSources.SelectedItems`. Con
                        ' los 10 x 200 ms de fábrica y `Thread.Sleep` en el hilo de UI, 50 `.osp` tomados
                        ' por BodySlide son 2 s de UI congelada POR ÍTEM — 100 s — más un modal por ítem.
                        ' El valor y su justificación son los mismos que ya están medidos para el otro
                        ' camino de lote (`OSP_Clases.CommitTextureJobs`): 0 ms con 1 reintento, 1861 ms
                        ' con los de fábrica.
                        ' ⛔ NO se pasa `sincronizar`: el default de `VolcarEncima` es el que manda, y acá
                        ' la durabilidad importa porque tres líneas abajo se BORRA EL ORIGEN.
                        ' ⚠️ CAMBIO DE CONDUCTA declarado: con un origen VACÍO el `Copy` dejaba un destino de
                        ' 0 bytes (medido); `VolcarEncima` se niega y deja el destino INTACTO — y acá eso
                        ' además evita borrar el origen, que es lo que importa.
                        Try
                            BSA_BA2_Library_DLL.EscrituraEnElLugar.VolcarEncima(actual, Nuevo, reintentos:=1)
                        Catch ex As Exception
                            ' El error se ACUMULA en el lote y se muestra una sola vez al final; el ítem no
                            ' se saca de la lista, así que el usuario ve qué quedó sin mover.
                            AnotarErrorDeLote(slidertomove.Nombre, ex)
                            Return
                        End Try
                        ' ⛔ Si el origen no se puede borrar (BodySlide lo tiene abierto), el proyecto queda en
                        ' las DOS carpetas: no se saca de la lista y se avisa, o el usuario termina con el mismo
                        ' pack duplicado apuntando a la misma salida.
                        Try
                            IO.File.Delete(actual)
                        Catch ex As Exception
                            AnotarErrorDeLote(slidertomove.Nombre,
                                              New IO.IOException("copied to the new folder, but the original could not be deleted: " & ex.Message, ex))
                            Return
                        End Try
                        IO.File.SetLastWriteTime(Nuevo, DateTime.Now)
                    End If
                End If
            End If
            ListViewSources.Items.Remove(ind)
        End If
    End Sub
    Private Sub ReloadExternalEditedProject()
        If Not _ExternalEditActive Then Exit Sub
        If IsNothing(_ExternalEditSlider) Then Exit Sub
        If _ExternalEditReloading Then Exit Sub

        _ExternalEditReloading = True
        Try
            _ExternalEditSlider.Reload(DeepAnalize_check.Checked, CreateSingleReloadContext())
            ProcessCollectedLoadIssues({_ExternalEditSlider.ParentOSP}, Ovewrite_DataFiles.Checked)
            RequestLeeShapes(True)
            _ExternalEditReloading = Not (Not _ExternalEditSlider.Unreadable_NIF And Not _ExternalEditSlider.Unreadable_Project)
        Catch ex As Exception
            MsgBox("External edit reload failed: " & ex.Message, MsgBoxStyle.Exclamation, "Error")
        Finally

        End Try
    End Sub
    Private Sub EndExternalEditSession(doFinalReload As Boolean)
        Dim lockedSlider = _ExternalEditSlider

        ExternalEditTimer.Stop()
        _ExternalEditActive = False
        _ExternalEditProcess = Nothing
        _ExternalEditReloading = False
        _ExternalEditSlider = Nothing
        _ExternalEditFromTarget = False

        ' ⛔ EL `Reload` CORRE SIEMPRE, HAYA GRABADO OS O NO — y siempre reconstruye `Shapes`/`Sliders`
        ' con objetos NUEVOS (`Lee_SlidersAndShapes`), de TODO el paquete. Las vistas que muestran alguno de
        ' sus proyectos sueltan sus mallas ahí (UnloadShapeData → WM_RenderExtensions.ReleaseViewsOf), y el
        ' `RequestLeeShapes(True)` de abajo vuelve a dibujar la selección.
        If doFinalReload AndAlso Not IsNothing(lockedSlider) Then
            Try
                lockedSlider.Reload(DeepAnalize_check.Checked, CreateSingleReloadContext())
            Catch ex As Exception
                MsgBox("Final external edit reload failed: " & ex.Message, MsgBoxStyle.Exclamation, "Error")
            End Try
            ProcessCollectedLoadIssues({lockedSlider.ParentOSP}, Ovewrite_DataFiles.Checked)
        End If
        _ExternalEditLastOspWrite = Date.MinValue

        Habilita_deshabilita()
        RequestLeeShapes(True)
    End Sub
    Private Function GetExistingExternalEditFiles(sliderset As SliderSet_Class) As List(Of String)
        Dim files As New List(Of String)

        If IsNothing(sliderset) Then Return files

        Try
            If Not IsNothing(sliderset.ParentOSP) AndAlso
           String.IsNullOrWhiteSpace(sliderset.ParentOSP.Filename) = False AndAlso
           IO.File.Exists(sliderset.ParentOSP.Filename) Then
                files.Add(sliderset.ParentOSP.Filename)
            End If
        Catch
        End Try

        Try
            If String.IsNullOrWhiteSpace(sliderset.SourceFileFullPath) = False AndAlso
           IO.File.Exists(sliderset.SourceFileFullPath) Then
                files.Add(sliderset.SourceFileFullPath)
            End If
        Catch
        End Try

        Try
            For Each osdPath In sliderset.OsdLocalFullPath
                If String.IsNullOrWhiteSpace(osdPath) = False AndAlso IO.File.Exists(osdPath) Then
                    files.Add(osdPath)
                End If
            Next
        Catch
        End Try

        Return files.Distinct(StringComparer.OrdinalIgnoreCase).ToList
    End Function

    Private Function GetLatestExternalEditWriteTime(sliderset As SliderSet_Class) As Date
        Dim latest As Date = Date.MinValue
        If IsNothing(sliderset) Then Return latest
        For Each f In GetExistingExternalEditFiles(sliderset)
            Try
                Dim dt = IO.File.GetLastWriteTime(f)
                If dt > latest Then latest = dt
            Catch
            End Try
        Next

        Return latest
    End Function
    Private Sub StartExternalEditSession(sliderset As SliderSet_Class, fromTarget As Boolean)
        If IsNothing(sliderset) Then Exit Sub

        If _ExternalEditActive Then
            MsgBox("An Outfit Studio editing session is already active.")
            Exit Sub
        End If

        _ExternalEditSlider = sliderset
        _ExternalEditFromTarget = fromTarget
        _ExternalEditReloading = False
        _ExternalEditLastOspWrite = GetLatestExternalEditWriteTime(sliderset)

        Try
            _ExternalEditProcess = Abre_Sliderset(sliderset, sliderset.ParentOSP.Filename)
        Catch ex As Exception
            _ExternalEditProcess = Nothing
            MsgBox(ex.Message, MsgBoxStyle.Exclamation, "Error")
        End Try

        If IsNothing(_ExternalEditProcess) Then
            _ExternalEditSlider = Nothing
            _ExternalEditFromTarget = False
            _ExternalEditLastOspWrite = Date.MinValue
            _ExternalEditActive = False
            _ExternalEditReloading = False
            Exit Sub
        End If


        _ExternalEditActive = True
        ExternalEditTimer.Start()
        Habilita_deshabilita()
    End Sub

    Private Sub ExternalEditTimer_Tick(sender As Object, e As EventArgs) Handles ExternalEditTimer.Tick
        If Not _ExternalEditActive Then
            ExternalEditTimer.Stop()
            Exit Sub
        End If

        If IsNothing(_ExternalEditSlider) Then
            EndExternalEditSession(False)
            Exit Sub
        End If

        If IsNothing(_ExternalEditProcess) Then
            EndExternalEditSession(True)
            Exit Sub
        End If

        Try
            If _ExternalEditProcess.HasExited Then
                EndExternalEditSession(True)
                Exit Sub
            End If
        Catch
            EndExternalEditSession(True)
            Exit Sub
        End Try

        Dim ospPath As String = _ExternalEditSlider.ParentOSP.Filename
        If IO.File.Exists(ospPath) = False Then Exit Sub

        Dim currentWrite As Date
        Try
            currentWrite = GetLatestExternalEditWriteTime(_ExternalEditSlider)
        Catch
            Exit Sub
        End Try

        If currentWrite > _ExternalEditLastOspWrite Then
            ReloadExternalEditedProject()
            If _ExternalEditReloading = False Then _ExternalEditLastOspWrite = currentWrite Else _ExternalEditReloading = False
        End If
    End Sub
    Private Shared Function Abre_Sliderset(sliderset As SliderSet_Class, OSP_Filename As String) As Process
        Dim second As String = Chr(34) + OSP_Filename + Chr(34)
        Dim first As String = Chr(34) + sliderset.Nombre + Chr(34)

        Dim Strat As New ProcessStartInfo With {
        .Arguments = ""
    }

        Strat.Arguments += "-proj" + " " + first + " " + second + " "
        Strat.Arguments = Strat.Arguments.Trim
        Strat.FileName = WM_Config.Current.OSExePath

        Dim pr As Process = Process.Start(Strat)
        If Not IsNothing(pr) Then
            pr.EnableRaisingEvents = True
        End If
        Return pr
    End Function

    Private Async Sub RefreshButtoClick(sender As Object, e As EventArgs) Handles RefreshButton.Click
        If CheckBoxReloadDict.Checked Then
            Await Lee_Listbox()
        Else
            Await Refresh_OSP_Files_From_Disk()
        End If
    End Sub
    Private Function Full_packs_Selected() As Boolean
        If ListViewSources.SelectedIndices.Count = 0 Then Return False
        Dim selecteds As Integer = ListViewSources.SelectedIndices.Count
        Dim packs As Integer = ListViewSources.SelectedItems.Cast(Of ListViewItem).Select(Function(pf) CType(pf.Tag, SliderSet_Class).ParentOSP).Distinct.Select(Function(pf) pf.SliderSets.Count).Sum
        Return selecteds = packs
    End Function

    Private Sub NewPackButton_Click(sender As Object, e As EventArgs) Handles NewPackButton.Click
        Dim nombre = InputBox("Pack name", "New pack", "")
        nombre = nombre.Trim
        If nombre = "" Then Exit Sub
        Dim selected_pack = OSP_Project_Class.Create_New(Path.Combine(Directorios.SliderSetsRoot, nombre + ".osp"), False, True)
        If Not IsNothing(selected_pack) Then
            ComboboxPacks.Items.Add(selected_pack)
            ComboboxPacks.SelectedItem = selected_pack
        End If
    End Sub

    Public preview_Control As PreviewControl = Nothing
    Private Diccionario_Leido As Boolean = False
    Private Async Sub OSPManager_Form_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        preview_Control = New PreviewControl With {.Dock = DockStyle.Fill}
        Panel_Preview_Container.Controls.Add(preview_Control)
        preview_Control.BringToFront()
        'SingleBoneCheck.Checked = preview_Control.Model.SingleBoneSkinning
        'RecalculateNormalsCheck.Checked = preview_Control.Model.RecalculateNormals
        Pone_checks()
        Dim initTask = InicializarAsync()
        preview_Control.ApplyResize(True)
        ' The floor is not copied here: FloorRenderer reads it from the config every time (one owner; plan pre-S7+S7, PISO).
        AddHandler preview_Control.FloorToggled, Sub(s, enabled)
                                                     Config_App.Current.Settings_RenderGrid = New Config_App.RenderGridSettings With {
                                                         .Enabled = enabled,
                                                         .Size = Config_App.Current.Settings_RenderGrid.Size,
                                                         .StepSize = Config_App.Current.Settings_RenderGrid.StepSize
                                                     }
                                                 End Sub
        Await initTask
    End Sub
    Private Async Function InicializarAsync() As Task
        If firstime Then
            Me.Select()
            Application.DoEvents()
            Await Diccionario()
            Application.DoEvents()
            Me.Enabled = True
            firstime = False
            Await Lee_Listbox()


            'Dim yy As New StikyNote
            'yy.Show()

        End If
    End Function
    Public Async Function Diccionario() As Task
        Me.Enabled = False
        ProgressBar1.Value = 0
        ProgressBar1.Minimum = 0
        ProgressBar1.Maximum = 1 ' Temporarily set; real value will be updated
        Await (Task.Delay(100)) ' Give time for the form to paint

        Dim progress = New Progress(Of (Stepn As String, Value As Integer, Max As Integer))(
        Sub(update)
            ProgressBar1.Maximum = update.Max
            ProgressBar1.Value = Math.Min(update.Value, update.Max)
        End Sub)
        ' ⛔ El diccionario se arma con la PRIORIDAD que sale del load order, así que si no hay Plugins.txt
        ' hay que decirlo ANTES de montar y no después: sin él ningún archive de mod entra al grupo de
        ' "plugins cargados", todos caen a huérfanos con orden negativo (por debajo de vanilla) y WM termina
        ' mostrando la malla/textura de vanilla donde va la del mod, sin un solo mensaje. No es bloqueo duro
        ' porque WM igual sirve para editar .osp sueltos — pero deja de ser mudo.
        WarnIfNoLoadOrder()
        WarnOfLoadOrderProblems()

        Dim cacheDir = IO.Path.Combine(Application.StartupPath, "Caches")
        IO.Directory.CreateDirectory(cacheDir)
        FilesDictionary_class.CacheDirectory = cacheDir
        ' includeInactiveArchives:=True — WM lets the user inspect/clone material from inactive
        ' mods, so their .ba2/.bsa content must be visible in the FilesDictionary. Active plugins
        ' (and loose files) still win on path conflict; inactives only fill gaps.
        Await FilesDictionary_class.Fill_DictionaryAsync(Directorios.Fallout4data, progress, includeInactiveArchives:=True)
        ProgressBar1.Value = 0

        ' Drenar errores acumulados por los workers del scan (BA2/loose/outer).
        ' NUNCA estos errores se muestran desde el worker — ahí colgaban la app
        ' con un MsgBox oculto detrás de la ventana principal.
        Dim scanErrors = FilesDictionary_class.DrainScanErrors()
        If scanErrors.Count > 0 Then
            Dim shown = scanErrors.Take(20).ToList()
            Dim extra = scanErrors.Count - shown.Count
            Dim body = String.Join(vbCrLf, shown)
            If extra > 0 Then body &= vbCrLf & $"... and {extra} more."
            MsgBox(body, vbExclamation Or vbOKOnly, "Dictionary scan errors")
        End If
    End Function

    ''' <summary>Una sola vez por sesión: avisa que no hay load order y ofrece elegir el Plugins.txt en el
    ''' acto. El flag evita convertir cada refresco del diccionario en un cartel — el usuario que eligió
    ''' seguir así ya contestó.</summary>
    Private _loadOrderWarningShown As Boolean = False

    Private Sub WarnIfNoLoadOrder()
        If _loadOrderWarningShown Then Return
        Dim problem = PluginManager.LoadOrderSourceProblem()
        If problem = "" Then Return
        _loadOrderWarningShown = True

        Dim answer = MessageBox.Show(
            problem & vbCrLf & vbCrLf &
            "Without it Wardrobe Manager cannot tell which mod wins a file conflict, so modded meshes, " &
            "textures and materials may show up as vanilla." & vbCrLf & vbCrLf &
            "Pick Plugins.txt now?" & vbCrLf &
            "   Yes — choose the file (remembered for this game)." & vbCrLf &
            "   No — carry on; archive priority will be wrong.",
            "Load order not found", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
        If answer <> DialogResult.Yes Then Return

        Using dlg As New OpenFileDialog()
            dlg.Title = "Select the game's Plugins.txt"
            dlg.Filter = "Plugins.txt|Plugins.txt|Text files (*.txt)|*.txt|All files (*.*)|*.*"
            dlg.CheckFileExists = True
            dlg.CheckPathExists = True
            dlg.Multiselect = False
            If dlg.ShowDialog() <> DialogResult.OK Then Return
            Config_App.Current.SetActivePluginsTxtOverride(dlg.FileName)
        End Using
        Config_App.SaveConfig()
    End Sub

    ''' <summary>Once per game and session: what the game does not load of its own load order and why, and what keeps it from loading at all. This app has no
    ''' window with the plugins, and the archives of a plugin that is not loaded go below every other one's: without this nobody would
    ''' know. Nothing to say, no message.</summary>
    Private ReadOnly _loadOrderProblemsShown As New HashSet(Of Config_App.Game_Enum)

    Private Sub WarnOfLoadOrderProblems()
        If _loadOrderProblemsShown.Contains(Config_App.Current.Game) Then Return
        Dim notes = PluginManager.ResolveLoadOrder()?.ProblemNotes()
        If notes Is Nothing OrElse notes.Count = 0 Then Return
        _loadOrderProblemsShown.Add(Config_App.Current.Game)
        Const Mostradas As Integer = 20
        MessageBox.Show(String.Join(vbCrLf, notes.Take(Mostradas)) & If(notes.Count > Mostradas, vbCrLf & $"... and {notes.Count - Mostradas} more.", "") &
                        vbCrLf & vbCrLf & "Wardrobe Manager goes on with the rest of the load order.",
                        "Load order", MessageBoxButtons.OK, MessageBoxIcon.Warning)
    End Sub

    Private Sub RadioButton1_CheckedChanged(sender As Object, e As EventArgs) Handles RadioButton1.CheckedChanged
        RequestLeeShapes()
    End Sub


    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles ButtonPreviewSelected.Click
        ButtonPreviewSelected.FlatStyle = FlatStyle.Flat
        ButtonDataSheetSelected.FlatStyle = FlatStyle.Standard
        ListView2.Visible = False
        preview_Control.Visible = True
        RequestLeeShapes()
    End Sub
    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles ButtonDataSheetSelected.Click
        ButtonPreviewSelected.FlatStyle = FlatStyle.Standard
        ButtonDataSheetSelected.FlatStyle = FlatStyle.Flat
        ListView2.Visible = True
        preview_Control.Visible = False
        RequestLeeShapes()
    End Sub

    Private Sub ComboBoxPresets_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxPresets.SelectedIndexChanged
        If ComboBoxPresets.SelectedIndex <> -1 Then
            WM_Config.Current.Default_Preset = ComboBoxPresets.SelectedItem.ToString
        End If
        RequestLeeShapes()
    End Sub
    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboboxPacks.SelectedIndexChanged
        Lee_Listbox_Targets()
        RequestLeeShapes()
        Habilita_deshabilita()
    End Sub

    Private Sub ListViewTargets_GotFocus(sender As Object, e As EventArgs) Handles ListViewTargets.GotFocus
        Last_List_focused = ListViewTargets
        RequestLeeShapes()
        Habilita_deshabilita()
    End Sub

    Private Sub ListViewSources_GotFocus(sender As Object, e As EventArgs) Handles ListViewSources.GotFocus
        Last_List_focused = ListViewSources
        RequestLeeShapes()
        Habilita_deshabilita()
    End Sub

    Private Sub ListView3_MouseDoubleClick(sender As Object, e As MouseEventArgs) Handles ListViewTargets.MouseDoubleClick
        If ListViewTargets.SelectedIndices.Count > 0 Then
            EditTargetButton.PerformClick()
        End If
    End Sub
    Private Sub ListView1_DoubleClick(sender As Object, e As EventArgs) Handles ListViewSources.DoubleClick
        If ListViewSources.SelectedIndices.Count = 1 Then ButtonSourceInternalEdit.PerformClick()
    End Sub



    ' Debounce timer: fires RequestLeeShapes only after the user has stopped
    ' changing selection for _selectionDebounceMs milliseconds.
    ' WinForms Timer runs on the UI thread — no synchronization needed.
    Private WithEvents TselectionDebounceTimer As New System.Windows.Forms.Timer With {.Interval = 180}

    Private Sub ListViewSources_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ListViewSources.SelectedIndexChanged
        TselectionDebounceTimer.Stop()
        TselectionDebounceTimer.Start() ' restart debounce window
    End Sub

    Private Sub ListViewTargets_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ListViewTargets.SelectedIndexChanged
        TselectionDebounceTimer.Stop()
        TselectionDebounceTimer.Start()
    End Sub

    Private Sub SelectionDebounceTimer_Tick(sender As Object, e As EventArgs) Handles TselectionDebounceTimer.Tick
        TselectionDebounceTimer.Stop() ' one-shot

        RequestLeeShapes()
        Habilita_deshabilita()
    End Sub

    Private Sub RenameButton_Click(sender As Object, e As EventArgs) Handles RenameButton.Click
        Empieza_Procesos(1)
        If MsgBox("Are you sure you want to rename " + ListViewTargets.SelectedIndices.Count.ToString + " items?", vbYesNo, "Confirm") = MsgBoxResult.No Then
            Termina_Procesos()
            Exit Sub
        End If
        Dim Source As SliderSet_Class = ListViewTargets.SelectedItems(0).Tag
        Dim Selected_Pack As OSP_Project_Class = ComboboxPacks.SelectedItem
        Rename_Clone_Target(Source, Selected_Pack, TextBox_TargetName.Text, True)
        Termina_Procesos()
    End Sub

    Private Async Sub ExtractSingleButton_Click(sender As Object, e As EventArgs) Handles ExtractSingleButton.Click
        Empieza_Procesos(ListViewTargets.SelectedItems.Count)
        If MsgBox("Are you sure you want to extract " + ListViewTargets.SelectedIndices.Count.ToString + " items?", vbYesNo, "Confirm") = MsgBoxResult.Yes Then
            Dim Origin_Pack As OSP_Project_Class = ComboboxPacks.Items(ComboboxPacks.SelectedIndex)
            For Each it In ListViewTargets.SelectedItems
                Dim Source As SliderSet_Class = it.Tag
                Dim nombre As String
                If ListViewTargets.SelectedIndices.Count = 1 Then
                    nombre = TextBox_TargetName.Text
                Else
                    nombre = Source.Nombre
                End If
                ' ⛔ ANTES ERA `If nombre.StartsWith(pre) Then nombre = nombre.Substring(pre.Length + 1)`,
                ' y fallaba de dos maneras:
                '   • con `nombre` IGUAL al del pack, `Substring(Length + 1)` se va de rango. Acá adentro
                '     eso es una excepción no controlada en un `Async Sub`, o sea que la levanta
                '     `MyApplication_UnhandledException` y CIERRA la aplicación (ApplicationEvents.vb:89,
                '     `ExitApplication = True`, que es deliberado: seguir viva escribiendo NIF sería peor).
                '   • `StartsWith` no garantiza que lo que sigue sea un separador: con el pack "Body" y la
                '     prenda "Bodysuit" recortaba 5 y devolvía "uit", comiéndose una letra en silencio.
                ' Se recorta sólo si hay algo que recortar Y detrás del prefijo hay un separador de
                ' verdad; los aceptados son espacio, guion y guion bajo (decisión del usuario, 24-ago-2026).
                Dim pre As String = Origin_Pack.Nombre
                If Not String.IsNullOrEmpty(pre) AndAlso nombre.Length > pre.Length AndAlso
                   nombre.StartsWith(pre, StringComparison.OrdinalIgnoreCase) AndAlso
                   (nombre(pre.Length) = " "c OrElse nombre(pre.Length) = "-"c OrElse nombre(pre.Length) = "_"c) Then
                    nombre = nombre.Substring(pre.Length + 1)
                End If
                ' Un `.osp` sin nombre no es un caso que valga la pena representar: se cae al de la fuente.
                If String.IsNullOrWhiteSpace(nombre) Then nombre = Source.Nombre
                Dim selected_pack = OSP_Project_Class.Create_New(Path.Combine(Directorios.SliderSetsRoot, nombre + ".osp"), False, False)
                If Not IsNothing(selected_pack) Then
                    Extract_Target(Source, selected_pack, nombre)
                End If
                ProgressBar1.Value += 1
            Next
            Await Refresh_OSP_Files_From_Disk()
        End If
        Termina_Procesos()
    End Sub

    Private Sub MergeIntoTargetButton_Click(sender As Object, e As EventArgs) Handles MergeIntoTargetButton.Click
        Empieza_Procesos(ListViewSources.SelectedItems.Count * ListViewTargets.SelectedItems.Count)
        OSP_Project_Class.Default_Memory_Pause = True
        If MsgBox("Are you sure you want to merge " + ListViewSources.SelectedIndices.Count.ToString + " items into " + ListViewTargets.SelectedIndices.Count.ToString + " items in category " + ComboboxPacks.Items(ComboboxPacks.SelectedIndex).ToString + "?", vbYesNo, "Confirm") = MsgBoxResult.Yes Then
            Dim selected_target As SliderSet_Class = Determina_Seleccionado_y_CambiaNombres(1)
            If IsNothing(selected_target) Then
                OSP_Project_Class.Default_Memory_Pause = False
                Termina_Procesos()
                Exit Sub
            End If
            Dim mergeTargetsBatch = ProjectLoadContext.CreateCollectOnly(False)
            For Each it In ListViewTargets.SelectedItems
                Dim target As SliderSet_Class = it.Tag
                If OSP_Project_Class.Load_and_Check_Shapedata(target, mergeTargetsBatch) = False Then Continue For
                Merge_Part(target, Nothing, False, mergeTargetsBatch)
                If CloneMaterialsCheck.Checked Then Clone_Materials_class.Clone_Materials_For_Project(target, Ovewrite_DataFiles.Checked, mergeTargetsBatch)
            Next
            FlushBatchLoadContext(mergeTargetsBatch)
            selected_target.Reload(DeepAnalize_check.Checked, CreateSingleReloadContext())
            ProcessCollectedLoadIssues({selected_target.ParentOSP}, Ovewrite_DataFiles.Checked)
        End If
        OSP_Project_Class.Default_Memory_Pause = False
        Termina_Procesos()
        RequestLeeShapes(True)
    End Sub

    Private Sub CloneButton_Click(sender As Object, e As EventArgs) Handles CloneButton.Click
        Empieza_Procesos(ListViewTargets.SelectedIndices.Count)
        If MsgBox("Are you sure you want to clone " + ListViewTargets.SelectedIndices.Count.ToString + " items?", vbYesNo, "Confirm") = MsgBoxResult.Yes Then
            For Each it In ListViewTargets.SelectedItems
                Dim Source As SliderSet_Class = it.Tag
                Dim nombre As String
                Dim Selected_Pack As OSP_Project_Class = ComboboxPacks.SelectedItem

                If ListViewTargets.SelectedIndices.Count = 1 Then
                    nombre = TextBox_TargetName.Text
                    If Selected_Pack.SliderSets.Any(Function(pf) pf.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)) Then
                        nombre += "_Clone"
                    End If
                Else
                    nombre = Source.Nombre + "_Clone"
                End If
                Rename_Clone_Target(Source, Selected_Pack, nombre, False)
            Next
        End If

        Termina_Procesos()
    End Sub

    Private Sub Wardrobe_Manager_Form_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        Config_App.SaveConfig()
        WM_Config.SaveConfig()
        ' The one release of the preview (PreviewControl.Release, ola 7g round 2b).
        PreviewControl.Release(preview_Control)
    End Sub

    Private Sub Wardrobe_Manager_Form_Load(sender As Object, e As EventArgs) Handles Me.Load
        ' Nombre del Designer + version REAL del ensamblado (la misma que compara VersionGate). Se pega aca y
        ' no en el .Designer.vb porque el disenador reescribe ese archivo y se lo comeria.
        Me.Text = VersionGate.TituloConVersion(Me.Text)
        TypeDescriptor.AddProvider(New FO4UnifiedMaterialProvider(), GetType(FO4UnifiedMaterial_Class))

        ' Ruteamos los issues Interactive al dialog bonito (ShowLoadIssuesDialog)
        ' en vez del MsgBox legacy de ShowInteractiveIssue. Si el form ya no esta
        ' visible (cierre de app), caemos al fallback.
        OSP_Project_Class.InteractiveIssueDisplay = Sub(issue As ProjectLoadIssue)
                                                        If IsNothing(issue) Then Return
                                                        Try
                                                            If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
                                                            If Me.InvokeRequired Then
                                                                Me.Invoke(Sub() ShowLoadIssuesDialog({issue}))
                                                            Else
                                                                ShowLoadIssuesDialog({issue})
                                                            End If
                                                        Catch
                                                        End Try
                                                    End Sub

        ' Batch equivalente: callers como BuildingForm acumulan issues durante un
        ' flujo largo y al final invocan este delegate con la lista completa, para
        ' mostrar un solo dialog agregado en vez de N popups.
        OSP_Project_Class.InteractiveIssueBatchDisplay = Sub(batch As IReadOnlyList(Of ProjectLoadIssue))
                                                             If IsNothing(batch) OrElse batch.Count = 0 Then Return
                                                             Try
                                                                 If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
                                                                 If Me.InvokeRequired Then
                                                                     Me.Invoke(Sub() ShowLoadIssuesDialog(batch))
                                                                 Else
                                                                     ShowLoadIssuesDialog(batch)
                                                                 End If
                                                             Catch
                                                             End Try
                                                         End Sub

        ' S5 F4.6 (D-S5-3, P-1) and rev-98: WM previews loose pieces - the checkbox "Render hidden segments" of the loose view class starts
        ' ON in every app (Config_App.LooseViewDefault: everything drawn, with the notice of what the game hides); a saved choice is
        ' respected (P-S5-9). WM declares no DefaultDrawHiddenSegments: it has no composite view.
        ' WM es un EDITOR: muestra todo, como OutfitStudio. Ver Config_App.DefaultShowHelperShapes.
        Config_App.DefaultShowHelperShapes = True
        Config_App.LoadConfig()
        WM_Config.LoadConfig()
        If WM_Config.Check_All_Folder = False Then
            Dim Config As New Config_Form()
            Config.ShowDialog(Me)
        End If
        Config_App.Current.theme = AppTheme.Dark
        'ThemeManager.SetTheme(Config_App.Current.theme, Me)

        If WM_Config.Check_All_Folder = False Then End
        Save_Shared()
        ComboBoxSize.SelectedIndex = CInt(WM_Config.Current.Bodytipe)

    End Sub

    Private Sub ButtonLoadHkxPose_Click(sender As Object, e As EventArgs) Handles ButtonLoadHkxPose.Click
        Try
            Logger.LogLazy(Function() "[HKX-POSE-UI] Load HKX picker clicked.")
            If SkeletonInstance.Default.HasSkeleton = False AndAlso SkeletonInstance.Default.LoadFromConfig(True, False) = False Then
                Logger.LogLazy(Function() "[HKX-POSE-UI] Import aborted: live preview skeleton is not loaded and LoadFromConfig failed.")
                MsgBox("Load a preview skeleton before importing an HKX pose.", vbOKOnly + vbCritical, "HKX Pose Import")
                Return
            End If

            Dim selectedSliderSet = CurrentPreviewSliderSet()
            If selectedSliderSet Is Nothing Then
                Logger.LogLazy(Function() "[HKX-POSE-UI] Import aborted: no selected slider set for preview.")
                MsgBox("Select a source or target project before importing an HKX pose.", vbOKOnly + vbExclamation, "HKX Pose Import")
                Return
            End If

            Dim selectedPreset As SlidersPreset_Class = Nothing
            If ComboBoxPresets.SelectedIndex <> -1 Then WM_SliderPresets.Presets.TryGetValue(ComboBoxPresets.Items(ComboBoxPresets.SelectedIndex).ToString(), selectedPreset)

            Dim selectedSize = If(ComboBoxSize.SelectedIndex >= 0, CType(ComboBoxSize.SelectedIndex, WM_Config.SliderSize), WM_Config.SliderSize.Default)
            Using picker As New HkxPoseImport_Form(selectedSliderSet, selectedPreset, selectedSize)
                If picker.ShowDialog(Me) <> DialogResult.Yes OrElse picker.ImportedResult Is Nothing Then
                    Logger.LogLazy(Function() "[HKX-POSE-UI] HKX picker cancelled or produced no result.")
                    Return
                End If

                Dim result = picker.ImportedResult
                Dim outPath = IO.Path.Combine(Directorios.PosesBSRoot, "WardrobeManagerPoses.xml")
                If SaveImportedHkxPoseXml(outPath, result.Pose) = False Then
                    Logger.LogLazy(Function() $"[HKX-POSE-UI] Save pose cancelled/failed path='{outPath}' pose='{result.Pose.Name}'.")
                    Return
                End If

                Dim key = result.Pose.ToString()
                Relee_Poses()
                If ComboBoxPoses.Items.Contains(key) = False Then ComboBoxPoses.Items.Add(key)
                ComboBoxPoses.SelectedIndex = ComboBoxPoses.Items.IndexOf(key)

                Logger.LogLazy(Function() $"[HKX-POSE-UI] Import saved pose='{result.Pose.Name}' key='{key}' output='{outPath}' skeletonStrategy={result.SkeletonSource} imported={result.ImportedBoneCount}")
                MsgBox("Import OK", vbOKOnly + vbInformation, "HKX Pose Import")
            End Using
        Catch ex As Exception
            Logger.LogLazy(Function() "[HKX-POSE-UI] Import exception: " & ex.ToString())
            MsgBox("Error importing HKX pose: " & ex.Message, vbOKOnly + vbCritical, "HKX Pose Import")
        Finally
            If preview_Control.WM_SceneReleased() Then RequestLeeShapes()   ' its form loads the project again, and may empty its pack
        End Try
    End Sub

    Private Function CurrentPreviewSliderSet() As SliderSet_Class
        Dim selected = Determina_Seleccionado_y_CambiaNombres()
        If RadioButton2.Checked OrElse (RadioButton3.Checked AndAlso Last_List_focused Is ListViewTargets) Then Return selected(1)
        Return selected(0)
    End Function

    Private Function SaveImportedHkxPoseXml(path As String, pose As Poses_class) As Boolean
        If pose Is Nothing OrElse String.IsNullOrWhiteSpace(pose.Name) Then Return False

        Dim keyName = Poses_class.KeyName(pose.Name, Poses_class.Pose_Source_Enum.WardrobeManager)
        Dim bodySlideKeyName = Poses_class.KeyName(pose.Name, Poses_class.Pose_Source_Enum.BodySlide)
        Dim existing As Poses_class = Nothing
        Dim existingKey As String = Nothing

        If WM_SliderPresets.Poses.TryGetValue(keyName, existing) Then existingKey = keyName
        If existing Is Nothing AndAlso WM_SliderPresets.Poses.TryGetValue(bodySlideKeyName, existing) Then existingKey = bodySlideKeyName

        If existing IsNot Nothing Then
            If String.Equals(If(existing.Filename, ""), path, StringComparison.OrdinalIgnoreCase) = False Then
                MsgBox("Pose " & pose.Name & " already exists in another file.", vbOKOnly + vbCritical, "HKX Pose Import")
                Return False
            End If
            If MsgBox("Pose " & pose.Name & " already exists. Do you want to overwrite it?", vbYesNo, "HKX Pose Import") = MsgBoxResult.No Then Return False
        End If

        Dim dir = IO.Path.GetDirectoryName(path)
        If IO.Directory.Exists(dir) = False Then IO.Directory.CreateDirectory(dir)

        ' ⚠️ SEED-IF-MISSING, fuera del alcance de la ley de EscrituraEnElLugar: el `If Exists = False`
        ' garantiza que esto no pisa nada. Quien pisa la pose del usuario es el `doc.Save` de abajo, y
        ' ése ya va por la ley. Se anota para que el próximo censo no lo levante como falso positivo.
        If IO.File.Exists(path) = False Then
            Dim newDoc As New XDocument(New XDeclaration("1.0", "UTF-8", Nothing), New XElement("PoseData"))
            newDoc.Save(path)
        End If

        Dim doc = XDocument.Load(path)
        If doc.Root Is Nothing Then doc.Add(New XElement("PoseData"))

        Dim selected = doc.Root.Elements("Pose").
            FirstOrDefault(Function(pf) String.Equals(CStr(pf.Attribute("name")?.Value), pose.Name, StringComparison.OrdinalIgnoreCase))

        If selected Is Nothing Then
            selected = New XElement("Pose", New XAttribute("name", pose.Name), New XAttribute("WMPose", "true"))
            doc.Root.Add(selected)
        ElseIf selected.Attribute("WMPose") Is Nothing Then
            selected.Add(New XAttribute("WMPose", "true"))
        Else
            selected.Attribute("WMPose").Value = "true"
        End If

        For Each boneElement In selected.Elements("Bone").ToList()
            boneElement.Remove()
        Next

        For Each tr In pose.Transforms.Where(Function(pf) pf.Value.Isidentity = False)
            selected.Add(New XElement("Bone",
                                      New XAttribute("name", tr.Key),
                                      New XAttribute("rotX", tr.Value.Yaw.ToString(CultureInfo.InvariantCulture)),
                                      New XAttribute("rotY", tr.Value.Pitch.ToString(CultureInfo.InvariantCulture)),
                                      New XAttribute("rotZ", tr.Value.Roll.ToString(CultureInfo.InvariantCulture)),
                                      New XAttribute("transX", tr.Value.X.ToString(CultureInfo.InvariantCulture)),
                                      New XAttribute("transY", tr.Value.Y.ToString(CultureInfo.InvariantCulture)),
                                      New XAttribute("transZ", tr.Value.Z.ToString(CultureInfo.InvariantCulture)),
                                      New XAttribute("scale", tr.Value.Scale.ToString(CultureInfo.InvariantCulture)), tr.Value.AtributosPerEje()))
        Next

        ' ⛔ Con copia y en el lugar: el archivo de poses es dato del usuario y puede tener muchas poses
        ' suyas, de las cuales esta importación toca UNA. Ver Ba2_Bsa_Library\EscrituraEnElLugar.vb.
        GuardarXDocumentConCopia(path, doc)
        pose.Filename = path
        pose.Source = Poses_class.Pose_Source_Enum.WardrobeManager
        WM_SliderPresets.Poses(keyName) = pose
        If existingKey IsNot Nothing AndAlso existingKey <> keyName Then WM_SliderPresets.Poses.Remove(existingKey)
        Return True
    End Function

    Private Sub Save_Shared()
        If IO.Directory.Exists(Directorios.SharedTexturesPath) = False Then
            IO.Directory.CreateDirectory(Directorios.SharedTexturesPath)
        End If
        Dim fil As String = IO.Path.Combine(Directorios.SharedTexturesPath, "gradient_Inverse.dds")
        If IO.File.Exists(fil) = False Then
            IO.File.WriteAllBytes(fil, My.Resources.gradient_Inverse)
        End If
        fil = IO.Path.Combine(Directorios.SharedTexturesPath, "gradient.dds")
        If IO.File.Exists(fil) = False Then
            IO.File.WriteAllBytes(fil, My.Resources.gradient)
        End If
    End Sub

    Private firstime As Boolean = True

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles MergeInSelectedButton.Click
        MergeIntoTargetButton.PerformClick()
    End Sub

    Private Sub Button1_Click_1(sender As Object, e As EventArgs) Handles ButtonBuildSingles.Click
        Empieza_Procesos(ListViewTargets.SelectedItems.Count)
        Dim lista As New List(Of SliderSet_Class)
        For Each it In ListViewTargets.SelectedItems
            Dim sliderset_target As SliderSet_Class = it.Tag
            ProgressBar1.Value += 1
            lista.Add(sliderset_target)
        Next
        Build(lista.ToArray)
        Termina_Procesos()
    End Sub
    Private Sub Build(que As SliderSet_Class())

        ' Constuye por motor
        Dim erroresHH As String = ""
        Dim artefactos As HashSet(Of String) = Nothing
        Dim bases As HashSet(Of String) = Nothing
        If WM_Config.Current.Settings_Build.OwnEngine Then
            Dim salida = BuildInternally(que)
            artefactos = salida.Artefactos
            bases = salida.Bases
        Else
            ' ⛔⛔ EL CHEQUEO DEL PRESET VA ANTES DEL BORRADO. Estaba adentro de Build_WithBS, o sea
            ' DESPUÉS de que el borrado previo ya se había llevado la salida de la corrida anterior:
            ' sin preset seleccionado se salía por `Exit Sub` y los archivos quedaban borrados y no
            ' rehechos. Con DeleteUnbuilt prendido por defecto, un click sin preset destruía el build.
            ' No es `Exit Sub`: `Me.Activate()` del final es parte del contrato de este método y sus dos
            ' llamadores no lo hacen (uno de ellos tampoco llama a Termina_Procesos).
            If PuedeConstruirConMotorExterno() Then
                ' ⛔ Con el motor de BodySlide el barrido NO puede correr al final: los archivos los escribe
                ' un proceso externo y no hay conjunto observable. Se conserva el borrado PREVIO, que es la
                ' conducta de siempre de DeleteUnbuilt en este camino — sacarlo dejaba la opción (que viene
                ' prendida por defecto) en no-op silencioso.
                BorrarAntesDeConstruirConMotorExterno(que)
                Build_WithBS(que)
            End If
            For Each sliderset_target In que
                ' Try por proyecto: SaveHighHeelBuild reescribe el NIF y ahora puede TIRAR (la escritura
                ' en el lugar propaga). Sin esto, una prenda irrescribible cortaba el lote entero y
                ' Termina_Procesos nunca corría: barras colgadas y el usuario sin saber qué quedó a medias.
                Try
                    ' the NIF of the disk in an object of its own: the project's may be on screen (and its caches name its blocks)
                    Dim fuente As New Nifcontent_Class_Manolo()
                    fuente.Load_Manolo(sliderset_target.SourceFileFullPath)
                    sliderset_target.ReadhighHeel(fuente)
                    sliderset_target.SaveHighHeelBuild()
                Catch ex As Exception
                    If erroresHH <> "" Then erroresHH += vbCrLf
                    erroresHH += sliderset_target.Nombre & ": " & ex.Message
                End Try
            Next
            If erroresHH <> "" Then
                MsgBox("Some projects could not be finished:" & vbCrLf & erroresHH,
                       vbExclamation Or vbOKOnly, "Build")
            End If
        End If
        ' Graba HH (Fallout)

        BorrarNoConstruidos(bases, artefactos)
        Me.Activate()
    End Sub

    ''' <summary>El borrado PREVIO del camino de BodySlide. El cuerpo vive en
    ''' <see cref="BuildingForm.BorrarAntesDeConstruirConMotorExterno"/>, junto a la derivación de nombres
    ''' que consume — acá quedaba el segundo cálculo que le sacaba el ".nif" a la raíz.</summary>
    Private Sub BorrarAntesDeConstruirConMotorExterno(que As SliderSet_Class())
        BuildingForm.BorrarAntesDeConstruirConMotorExterno(que)
    End Sub

    ''' <summary>"Delete unbuilt". El cuerpo vive en <see cref="BuildingForm.BorrarNoConstruidos"/>: es
    ''' `Friend Shared` para que lo consuma TAMBIÉN el CLI (<c>WM_Cli</c>), donde la opción era un no-op
    ''' silencioso, y para que un gate pueda invocarlo sin construir el formulario entero.</summary>
    Private Sub BorrarNoConstruidos(bases As HashSet(Of String), artefactos As HashSet(Of String))
        BuildingForm.BorrarNoConstruidos(bases, artefactos)
    End Sub

    Private Function BuildInternally(que As SliderSet_Class()) As (Artefactos As HashSet(Of String), Bases As HashSet(Of String))
        Dim Selected_Combo_Preset As SlidersPreset_Class = Nothing
        Dim Selected_Combo_Pose As Poses_class = Nothing
        If ComboBoxPresets.SelectedIndex <> -1 Then WM_SliderPresets.Presets.TryGetValue(ComboBoxPresets.Items(ComboBoxPresets.SelectedIndex), Selected_Combo_Preset)
        If ComboBoxPoses.SelectedIndex <> -1 Then WM_SliderPresets.Poses.TryGetValue(ComboBoxPoses.Items(ComboBoxPoses.SelectedIndex), Selected_Combo_Pose)
        Dim Builder As New BuildingForm(que, Selected_Combo_Preset, Selected_Combo_Pose)
        Builder.ShowDialog()
        Return (Builder.ArtefactosDelBuild, Builder.BasesDelBuild)
    End Function
    ''' <summary>¿Se puede lanzar el build con el motor de BodySlide? Es lo ÚNICO que hay que
    ''' comprobar antes de que el borrado previo toque un archivo.
    ''' <para>⛔ EL CHEQUEO DEL PRESET VIVE ACÁ, SEPARADO DE LA EJECUCIÓN, y ése es todo el punto. Estaba
    ''' adentro de <see cref="Build_WithBS"/>, DESPUÉS de que <c>BorrarAntesDeConstruirConMotorExterno</c>
    ''' ya había borrado la salida de la corrida anterior: sin preset seleccionado el método salía por
    ''' `Exit Sub` y dejaba los archivos borrados y no rehechos.</para></summary>
    Private Function PuedeConstruirConMotorExterno() As Boolean
        If IsNothing(ComboBoxPresets.SelectedItem) Then
            MsgBox("Please select a preset before building.", vbOKOnly + vbExclamation, "No Preset Selected")
            Return False
        End If
        Return True
    End Function

    Private Sub Build_WithBS(que As SliderSet_Class())
        ' El preset ya se validó antes del borrado previo (ver PuedeConstruirConMotorExterno). Se vuelve
        ' a mirar por contrato: este método no puede depender de que su único llamador se acuerde.
        If Not PuedeConstruirConMotorExterno() Then Exit Sub

        Dim results = Create_Group_Build(que)
        Dim temposdfile = results(0)
        Dim TempGroupfile = results(1)
        Dim errorTemporales = results(2)

        ' ⛔⛔ SI LOS TEMPORALES NO SE ESCRIBIERON, NO SE LANZA BODYSLIDE. Antes esto se ignoraba: el
        ' `Catch` de Create_Group_Build era mudo en Release y devolvía las dos rutas igual, así que
        ' BodySlide arrancaba y leía el `SliderGroups\Temp_WM_Builder.xml` y el `.osp` de la corrida
        ' ANTERIOR — construía el lote viejo, con la barra de progreso avanzando y sin un solo aviso.
        ' Construir el lote equivocado es estrictamente peor que no construir.
        If Not String.IsNullOrEmpty(errorTemporales) Then
            MsgBox("The build could not be prepared and BodySlide was NOT launched (building now would " &
                   "rebuild the PREVIOUS batch): " & vbCrLf & vbCrLf & errorTemporales,
                   vbCritical Or vbOKOnly, "Build")
            Exit Sub
        End If

        Dim first = Chr(34) + "Temp_WM_Builder" + Chr(34)
        Dim second = Chr(34) + ComboBoxPresets.SelectedItem.ToString + Chr(34)
        Dim third = Chr(34) + Directorios.Fallout4data + Chr(34)
        Dim Strat As New ProcessStartInfo With {
            .WindowStyle = ProcessWindowStyle.Normal,
            .Arguments = ""
        }
        Strat.Arguments += "/gbuild" + " " + first + " " + "/t" + " " + third + " " + " /p" + " " + second + IIf(WM_Config.Current.Settings_Build.SaveTri, " /tri", "") + " "
        Strat.Arguments = Strat.Arguments.Trim
        Strat.FileName = WM_Config.Current.BSExePath
        Dim proc = Process.Start(Strat)
        If proc IsNot Nothing Then proc.WaitForExit()

        If IO.File.Exists(temposdfile) Then IO.File.Delete(temposdfile)
        If IO.File.Exists(TempGroupfile) Then IO.File.Delete(TempGroupfile)

    End Sub
    ''' <summary>Escribe los dos temporales que consume el <c>/gbuild</c> de BodySlide y devuelve
    ''' <c>{osp, xml, error}</c>: el tercer elemento es "" si los DOS quedaron escritos, o el motivo del
    ''' fallo si alguno no.
    ''' <para>⛔ EL TERCER ELEMENTO NO ES DECORATIVO: <see cref="Build_WithBS"/> NO lanza BodySlide si
    ''' viene con texto. Antes esta función tenía un `Catch` mudo (`#If DEBUG Then Debugger.Break()`) y
    ''' devolvía las dos rutas pasara lo que pasara, así que un temporal que no se pudo escribir —el XML
    ''' con el atributo OCULTO que deja OneDrive, el `.osp` tomado— terminaba en BodySlide construyendo
    ''' el LOTE ANTERIOR en silencio.</para></summary>
    Public Shared Function Create_Group_Build(que As SliderSet_Class()) As String()
        Dim Otufits As New List(Of String)
        Dim DummyOSP As New OSP_Project_Class
        Dim nombre As String
        Dim idx As Integer = 0
        Dim TempOSDFile = IO.Path.Combine(Directorios.SliderSetsRoot, "Temp_WM_Builder.osp")
        Dim TempGroupFile As String = IO.Path.Combine(WM_Config.BsPath, "SliderGroups\Temp_WM_Builder.xml")
        Dim errorTemporales As String = ""
        Try
            ' ⛔ Acá había un borrado de los dos temporales antes de escribirlos: bajo Mod Organizer eso
            ' los sacaba del mod y los volvía a crear en `overwrite`. Se sobrescriben en el lugar — por
            ' eso el Save_Pack_As de abajo va con Overwrite:=True: sin el borrado previo, con False
            ' TIRARÍA "OSP File already exists" y el build saldría con el lote anterior, en silencio.
            If IO.Directory.Exists(IO.Path.GetDirectoryName(TempGroupFile)) = False Then IO.Directory.CreateDirectory(IO.Path.GetDirectoryName(TempGroupFile))
            For Each sliderset_target In que
                idx += 1
                Try
                    Dim NodoClone = DummyOSP.xml.ImportNode(sliderset_target.Nodo.Clone, True)
                    Dim builder As New SliderSet_Class(NodoClone, DummyOSP)
                    nombre = "Temporary_WM_Builder" + idx.ToString + builder.Nombre
                    builder.Nombre = nombre
                    DummyOSP.xml.DocumentElement.AppendChild(builder.Nodo)
                    ' ⛔ EL `Add` VA DESPUES DEL `AppendChild`, Y NO ES ESTILO. `Otufits` es lo que se
                    ' escribe en el group .xml, o sea la lista de miembros del lote; el `.osp` temporal es
                    ' lo que sale del DOM. Con el `Add` ANTES, cualquier fallo del `ImportNode` /
                    ' `AppendChild` dejaba el nombre ANUNCIADO en el group y el nodo AFUERA del `.osp`:
                    ' BodySlide recibia un grupo que nombra un proyecto que su `.osp` no tiene. Poniendolo
                    ' despues, la lista sólo nombra lo que de verdad entro al documento.
                    Otufits.Add(nombre)

                Catch ex As Exception
                    ' ⛔ Y EL CATCH DEJA DE SER MUDO. Este metodo PROMETE el motivo: su resultado viaja en
                    ' `errorTemporales` y el llamador lo muestra ("...rebuild the PREVIOUS batch"). Con el
                    ' `Catch` vacio, un proyecto que no entraba al lote desaparecia sin una palabra y el
                    ' usuario construia un lote incompleto creyendolo completo — el `Debugger.Break()` solo
                    ' existe en DEBUG, asi que en Release no quedaba NADA.
                    ' Se ACUMULA (no se pisa): si fallan varios, el mensaje los tiene que nombrar a todos.
                    errorTemporales &= If(errorTemporales = "", "", vbCrLf) &
                                       $"· '{sliderset_target.Nombre}': {ex.Message}"
#If DEBUG Then
                    Debugger.Break()
#End If
                End Try
            Next
            DummyOSP.Save_Pack_As(TempOSDFile, True)

            ' ⛔ NO `IO.File.CreateText`: pide CREATE_ALWAYS, y CREATE_ALWAYS sobre un destino con
            ' FILE_ATTRIBUTE_HIDDEN da ACCESS_DENIED. La ley y su porqué viven en
            ' Ba2_Bsa_Library\EscrituraEnElLugar.vb. Va por `Escribir` (sin copia): este XML es
            ' REGENERABLE — se rehace entero en cada build y se borra al terminar.
            Dim contenido As New Text.StringBuilder()
            contenido.AppendLine("<?xml version=" + Chr(34) + "1.0" + Chr(34) + " encoding=" + Chr(34) + "UTF-8" + Chr(34) + "?>")
            contenido.AppendLine("<SliderGroups>")
            contenido.AppendLine("<Group name =" + Chr(34) + "Temp_WM_Builder" + Chr(34) + ">")
            For Each out In Otufits
                contenido.AppendLine("<Member name =" + Chr(34) + out + Chr(34) + "/>")
            Next
            contenido.AppendLine("</Group>")
            contenido.AppendLine("</SliderGroups>")
            ' conBom:=False = lo que emitía File.CreateText (UTF8NoBOM). El lector es BodySlide.
            EscribirTextoUtf8(TempGroupFile, contenido.ToString(), conCopia:=False, conBom:=False)

        Catch ex As Exception
            ' ⛔ ESTE CATCH ERA MUDO (`#If DEBUG Then Debugger.Break()`), o sea que en Release no dejaba
            ' rastro y la función devolvía las dos rutas como si todo hubiera salido bien. El costo era
            ' un build del LOTE ANTERIOR, en silencio. Ahora el motivo sube y Build_WithBS no lanza nada.
            ' ⛔ ACUMULA, no pisa: si ademas hubo proyectos que no entraron al lote (el Catch por ítem de
            ' arriba), ese motivo es TAN necesario como este y perderlo deja al usuario con medio
            ' diagnostico.
            errorTemporales &= If(errorTemporales = "", "", vbCrLf) & ex.Message
#If DEBUG Then
            Debugger.Break()
#End If
        End Try

        Return {TempOSDFile, TempGroupFile, errorTemporales}

    End Function


    Private Sub Relee_Presets()
        Dim old_str As String
        If ComboBoxPresets.SelectedIndex <> -1 Then
            old_str = ComboBoxPresets.Items(ComboBoxPresets.SelectedIndex).ToString
        Else
            old_str = WM_Config.Current.Default_Preset
        End If
        Dim ordered = WM_SliderPresets.Presets.Keys.Order.ToArray
        ComboBoxPresets.SuspendLayout()
        ComboBoxPresets.BeginUpdate()
        ComboBoxPresets.Items.Clear()
        ComboBoxPresets.Items.AddRange(ordered)
        ComboBoxPresets.SeleccionarExactoOPrimero(old_str)
        ComboBoxPresets.EndUpdate()
        ComboBoxPresets.ResumeLayout()
    End Sub

    Private Sub Relee_Poses()
        Dim old_str As String
        If ComboBoxPoses.SelectedIndex <> -1 Then
            old_str = ComboBoxPoses.Items(ComboBoxPoses.SelectedIndex).ToString
        Else
            old_str = "None (Wardrobe Manager pose)"
        End If
        Dim ordered = WM_SliderPresets.Poses.Keys.Order.ToArray
        ComboBoxPoses.SuspendLayout()
        ComboBoxPoses.BeginUpdate()
        ComboBoxPoses.Items.Clear()
        ComboBoxPoses.Items.AddRange(ordered)
        ComboBoxPoses.SeleccionarExactoOPrimero(old_str)
        ComboBoxPoses.EndUpdate()
        ComboBoxPoses.ResumeLayout()
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles ButtonSourceInternalEdit.Click
        Empieza_Procesos(1)
        ' ⛔ ACÁ HABÍA UN `Dim Editor As New Editor_Form` QUE NADIE USABA: `Open_Editor` construye el suyo
        ' unas líneas más abajo. Cada clic armaba un formulario completo —con todos sus controles y su
        ' PreviewControl, que arranca un temporizador de 16 ms en el ctor— que no se mostraba ni se
        ' disponía nunca. Al no llegar a `Shown`, su temporizador tampoco lo paraba nadie.
        Dim sliderset_Source = Determina_Seleccionado_y_CambiaNombres(0)
        If IsNothing(sliderset_Source) Then
            Termina_Procesos()
            Exit Sub
        End If
        If sliderset_Source.Unreadable_NIF Or sliderset_Source.Unreadable_Project Then
            MsgBox("The project is unreadable.", vbOKOnly + vbCritical, "Error")
            Termina_Procesos()
            Exit Sub
        End If
        Open_Editor(sliderset_Source, False)
    End Sub
    Private Sub ButtonEditInternally_Click(sender As Object, e As EventArgs) Handles ButtonEditInternally.Click
        Empieza_Procesos(1)
        Dim sliderset_target = Determina_Seleccionado_y_CambiaNombres(1)
        If IsNothing(sliderset_target) Then
            Termina_Procesos()
            Exit Sub
        End If
        If sliderset_target.Unreadable_NIF Or sliderset_target.Unreadable_Project Then
            MsgBox("The project is unreadable.", vbOKOnly + vbCritical, "Error")
            Termina_Procesos()
            Exit Sub
        End If
        Open_Editor(sliderset_target, True)
    End Sub
    Private Sub Open_Editor(selected As SliderSet_Class, Grabable As Boolean)
        Dim Editor As New Editor_Form
        Dim presetName As String = If(ComboBoxPresets.SelectedItem?.ToString, "")
        Dim poseName As String = If(ComboBoxPoses.SelectedItem?.ToString, "")
        Editor.Lee_Edit(selected, presetName, poseName)
        Editor.Grabable = Grabable
        Editor.SingleBoneCheck.Checked = SingleBoneCheck.Checked
        Editor.RecalculateNormalsCheck.Checked = RecalculateNormalsCheck.Checked
        Dim resultado = Editor.ShowDialog(Me)
        ' The Editor writes the box to the config (Editor_Form CheckBox1_CheckedChanged_1): this window's box and its preview follow it. Its
        ' handler reloads when it changed; without this, the next Open_Editor assigns the old value over the new one without an event.
#If DEBUG Then
        ' WmMismaEscenaGate --ola7g [r2-8 box main]: the main window keeps its old box.
        If Not WM_RenderExtensions.GateMutantOn("editor-main-box-not-synced") Then RecalculateNormalsCheck.Checked = Config_App.Current.Setting_RecalculateNormals
#Else
        RecalculateNormalsCheck.Checked = Config_App.Current.Setting_RecalculateNormals
#End If
        If Editor.MaterialesGuardados.Count > 0 AndAlso Not WM_RenderExtensions.GateMutantOn("ed10-others-not-unloaded") Then OSP_Project_Class.DescargarLosQueUsan(Editor.MaterialesGuardados, selected)
        If resultado <> DialogResult.Abort Then
            selected.Reload(DeepAnalize_check.Checked, CreateSingleReloadContext())
            ProcessCollectedLoadIssues({selected.ParentOSP}, Ovewrite_DataFiles.Checked)
            Relee_Presets()
            Relee_Poses()
            Termina_Procesos()
            RequestLeeShapes(True)
        Else
            Termina_Procesos()
            RefrescarVista()
        End If
    End Sub
    Private Sub ListViewTargets_DoubleClick(sender As Object, e As EventArgs) Handles ListViewTargets.DoubleClick
        If ListViewTargets.SelectedIndices.Count = 1 Then ButtonEditInternally.PerformClick()
    End Sub

    Private Sub Button4_Click_1(sender As Object, e As EventArgs) Handles ButtonBuildFullPack.Click
        Dim ques(ListViewTargets.Items.Count - 1) As SliderSet_Class
        For i = 0 To ListViewTargets.Items.Count - 1
            ques(i) = ListViewTargets.Items(i).Tag
        Next
        Build(ques)
    End Sub

    Private Sub Wardrobe_Manager_Form_Closing(sender As Object, e As CancelEventArgs) Handles Me.Closing

    End Sub

    Private Sub Button4_Click_2(sender As Object, e As EventArgs) Handles ButtonOpenConfig.Click
        Empieza_Procesos(0)
        Dim old_game = Config_App.Current.Game
        Dim old_Data = Config_App.Current.FO4EDataPath
        Dim old_OS = WM_Config.Current.OSExePath
        Dim old_BS = WM_Config.Current.BSExePath
        Dim old_SK = Config_App.Current.SkeletonPath

        Dim Config As New Config_Form
        Dim Oldtheme = Config_App.Current.theme
        Config.ShowDialog(Me)
        While WM_Config.Check_All_Folder = False
            If MsgBox("Path error. Do you want to correct it, or exit?", vbYesNo, "Warning") = MsgBoxResult.No Then Me.Close() : Exit Sub
            Config.ShowDialog(Me)
        End While
        'If Config_App.Current.theme <> Oldtheme Then ThemeManager.SetTheme(Config_App.Current.theme, Me)
        SingleBoneCheck.Checked = Config_App.Current.Setting_SingleBoneSkinning
        RecalculateNormalsCheck.Checked = Config_App.Current.Setting_RecalculateNormals
        ' (the floor follows the config by itself: FloorRenderer reads it every time; plan pre-S7+S7, PISO)
        Dim reproces_dic As Boolean = False
        If old_game <> Config_App.Current.Game Then
            reproces_dic = True
            ' El rig de luces es POR JUEGO (Config_App.ActiveLights): cambiar de juego cambia la
            ' iluminación del preview. El render lo lee en vivo, así que alcanza con forzar un repaint.
            OnLightRigChanged()
        End If
        If old_Data <> Config_App.Current.FO4EDataPath Then reproces_dic = True
        If old_OS <> WM_Config.Current.OSExePath Then reproces_dic = True
        If old_BS <> WM_Config.Current.BSExePath Then reproces_dic = True
        If old_SK <> Config_App.Current.SkeletonPath Then reproces_dic = True
        CheckBoxReloadDict.Checked = reproces_dic
        Termina_Procesos()
        RefreshButton.PerformClick()
    End Sub

    Private Sub ButtonDeleteSource_Click(sender As Object, e As EventArgs) Handles ButtonDeleteSource.Click
        Empieza_Procesos(ListViewSources.SelectedItems.Count * 2)
        If MsgBox("Are you sure you want to delete " + ListViewSources.SelectedIndices.Count.ToString + " items?" + MaterialesQueQuedan(ListViewSources), vbCritical + vbYesNo, "Confirm") = MsgBoxResult.Yes Then
            Dim toremove(ListViewSources.SelectedItems.Count - 1) As ListViewItem
            ListViewSources.SelectedItems.CopyTo(toremove, 0)
            For Each it In toremove
                Dim sliderset_Source As SliderSet_Class = it.Tag
                ProgressBar1.Value += 1
                sliderset_Source.ParentOSP.RemoveProject(sliderset_Source)
                If sliderset_Source.ParentOSP.SliderSets.Count = 0 Then
                    If sliderset_Source.ParentOSP.IsManoloPack = False Then
                        IO.File.Delete(sliderset_Source.ParentOSP.Filename)
                    Else
                        Remove_Empty_Pack(sliderset_Source)
                    End If
                End If
                ListViewSources.Items.Remove(it)
            Next
            RequestLeeShapes(True)
        End If
        Termina_Procesos()
    End Sub

    Private Sub CheckBox2_CheckedChanged(sender As Object, e As EventArgs) Handles SingleBoneCheck.CheckedChanged
        If _sincronizandoEspejosRender Then Exit Sub   ' ver OnRenderSettingsChanged
        If IsNothing(preview_Control) Then Exit Sub
        Config_App.Current.Setting_SingleBoneSkinning = SingleBoneCheck.Checked      ' the preview reads it (PreviewModel.SingleBoneSkinning)
        ComboBoxPoses.Enabled = Not SingleBoneCheck.Checked
        preview_Control.WM_RequestReload()
        RequestLeeShapes()
    End Sub

    Private Sub Exclude_Reference_Checkbox_CheckedChanged(sender As Object, e As EventArgs) Handles Exclude_Reference_Checkbox.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_ExcludeReference = Exclude_Reference_Checkbox.Checked
    End Sub

    Private Sub PhysicsCheckbox_CheckedChanged(sender As Object, e As EventArgs) Handles PhysicsCheckbox.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        Config_App.Current.Setting_KeepPhysics = PhysicsCheckbox.Checked
    End Sub
    Private Sub CheckBoxFixUncloned_CheckedChanged(sender As Object, e As EventArgs) Handles CheckBoxFixUncloned.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_Fix_Uncloned = CheckBoxFixUncloned.Checked
    End Sub


    Private Sub CloneMaterialsCheck_CheckedChanged(sender As Object, e As EventArgs) Handles CloneMaterialsCheck.CheckedChanged
        CheckBoxFixUncloned.Enabled = CloneMaterialsCheck.Checked AndAlso DeepAnalize_check.Checked
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_Clone_Materials = CloneMaterialsCheck.Checked
    End Sub

    Private Sub Ovewrite_DataFiles_CheckedChanged(sender As Object, e As EventArgs) Handles Ovewrite_DataFiles.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_OverWrite = Ovewrite_DataFiles.Checked
    End Sub

    Private Sub Auto_Move_Check_CheckedChanged(sender As Object, e As EventArgs) Handles Auto_Move_Check.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_Automove = Auto_Move_Check.Checked

    End Sub

    Private Sub OutputDirChangeCheck_CheckedChanged(sender As Object, e As EventArgs) Handles OutputDirChangeCheck.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_ChangeOutDir = OutputDirChangeCheck.Checked
    End Sub
    Private Sub Pone_checks()
        OutputDirChangeCheck.Checked = WM_Config.Current.Setting_ChangeOutDir
        Auto_Move_Check.Checked = WM_Config.Current.Setting_Automove
        Ovewrite_DataFiles.Checked = WM_Config.Current.Setting_OverWrite
        CloneMaterialsCheck.Checked = WM_Config.Current.Setting_Clone_Materials
        PhysicsCheckbox.Checked = Config_App.Current.Setting_KeepPhysics
        Exclude_Reference_Checkbox.Checked = WM_Config.Current.Setting_ExcludeReference
        SingleBoneCheck.Checked = Config_App.Current.Setting_SingleBoneSkinning
        RecalculateNormalsCheck.Checked = Config_App.Current.Setting_RecalculateNormals
        ShowCollectionsCheck.Checked = WM_Config.Current.Setting_ShowCollections
        ShowCBBECheck.Checked = WM_Config.Current.Setting_ShowCBBE
        CheckShowpacks.Checked = WM_Config.Current.Setting_Showpacks
        CheckBoxFixUncloned.Checked = WM_Config.Current.Setting_Fix_Uncloned

    End Sub

    Private Sub CheckShowpacks_CheckedChanged(sender As Object, e As EventArgs) Handles CheckShowpacks.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_Showpacks = CheckShowpacks.Checked
    End Sub

    Private Sub ShowCBBECheck_CheckedChanged(sender As Object, e As EventArgs) Handles ShowCBBECheck.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_ShowCBBE = ShowCBBECheck.Checked
    End Sub

    Private Sub CheckBox1_CheckedChanged(sender As Object, e As EventArgs) Handles ShowCollectionsCheck.CheckedChanged
        If IsNothing(preview_Control) Then Exit Sub
        WM_Config.Current.Setting_ShowCollections = ShowCollectionsCheck.Checked
    End Sub

    Private Sub Button1_Click_2(sender As Object, e As EventArgs) Handles ButtonCreateFromNif.Click
        Dim dict_used As FilesDictionary_class.DictionaryFilePickerConfig = FilesDictionary_class.ALLMeshesDictionary_Filter
        Dim filtered = FilesDictionary_class.GetFilteredKeys(dict_used)
        Dim initialKey As String = ""

        Using frm As New Create_from_Nif_Form(filtered, dict_used.RootPrefix, dict_used.AllowedExtensions, initialKey)
            If frm.ShowDialog() = DialogResult.Yes Then
                RefreshButton.PerformClick()
            Else
                RefrescarVista()
            End If
        End Using
    End Sub

    Private Sub ComboBoxPoses_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBoxPoses.SelectedIndexChanged
        RequestLeeShapes()
    End Sub

    ''' <summary>⛔⛔ LA ÚNICA SEDE de «elegir el esqueleto»: el picker del DICCIONARIO, que ve los
    ''' sueltos Y los BA2/BSA. Existe como función compartida porque la elección tenía DOS sedes — esta
    ''' y un <c>OpenFileDialog</c> en <c>Config_Form.Button4</c> (<c>Search_Nif</c>) —, y la segunda
    ''' ofrecía un universo distinto: el diálogo del sistema no ve dentro de los archives, así que
    ''' desde el diálogo de configuración el esqueleto vanilla no se podía elegir y desde el formulario
    ''' principal sí. Dos sedes de una misma ley siempre terminan divergiendo; ésta ya lo había hecho.
    ''' <para>La semilla es la clave del diccionario, relativa a <c>Data</c>. Si el esqueleto
    ''' configurado vive FUERA de <c>Data</c> —el <c>res\skeleton_*.nif</c> de BodySlide, que es el
    ''' valor por defecto de <see cref="Directorios.SkeletonPath"/>— <c>GetRelativePath</c> devuelve una
    ''' ruta con <c>..</c> que no es clave de nada y el picker abre en la raíz del árbol, que es lo
    ''' correcto: no hay dónde posicionarse.</para>
    ''' <para>⛔ El picker SÓLO puede ofrecer lo que está bajo <c>Data</c>, y el esqueleto por defecto
    ''' de la app —el <c>res\skeleton_*.nif</c> que trae BodySlide— vive AFUERA. Acá había escrito que
    ''' la caja de texto de <c>Config_Form</c> quedaba como camino de escape: era FALSO, el diseñador
    ''' la declara <c>ReadOnly</c> y nada lee lo que se tipee. El camino real es el botón «Auto» de esa
    ''' misma fila, que repone el default; el picker cubre lo que el juego trae, que es lo que el
    ''' diálogo del sistema no podía ofrecer.</para>
    ''' <para>⛔ Y LO QUE ENTRE LOS DOS NO SE CUBRE, dicho acá para que no haya que descubrirlo usando
    ''' la app: un esqueleto arbitrario FUERA de <c>Data</c> que no sea el de BodySlide (por ejemplo
    ''' <c>D:\mis_esqueletos\x.nif</c>) ya no se puede elegir desde la interfaz. Es una capacidad que el
    ''' <c>OpenFileDialog</c> daba y ésta no. El usuario lo decidió así el 22-sep, con la alternativa
    ''' sobre la mesa (un botón «Other…», que pondría ROJO al gate de pickers por su propia ley).</para>
    ''' <para>Devuelve la ruta ABSOLUTA (<c>Data</c> + clave), o "" si el usuario canceló. El que llama
    ''' hace sus propios efectos: acá se recarga el esqueleto y se limpia el render; en
    ''' <c>Config_Form</c> se refresca la caja y se invalida la instancia.</para></summary>
    Friend Shared Function ElegirEsqueletoConPicker(owner As IWin32Window) As String
        Dim dict_used As FilesDictionary_class.DictionaryFilePickerConfig = FilesDictionary_class.ALLMeshesDictionary_Filter
        ' The settings window can have the other game chosen while the files are still the ones of the game loaded before: the tree would offer
        ' that game's skeletons with a path of the new one.
        If FilesDictionary_class.FO4Path <> "" AndAlso Not FilesDictionary_class.IsMountedData(Directorios.Fallout4data) Then
            MessageBox.Show(owner,
                            "The files of the game you just chose are not loaded yet, so its skeletons cannot be listed." & vbCrLf & vbCrLf &
                            "Close this window to load them, then pick the skeleton. Until then the game's default skeleton is used.",
                            "Pick the skeleton", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return ""
        End If
        ' ⛔ LA MISMA GUARDA QUE `PickerDeAssets`, y por el mismo motivo: el diccionario se llena en una
        ' tarea de fondo, así que un botón apretado temprano abría un árbol VACÍO sin decir por qué.
        ' Acá el `GetFilteredKeys` iba pelado — y desde este delta entran los DOS formularios de WM por
        ' esta función, así que el agujero valía doble. No se reusa `ElegirEnCaja` porque esta sede
        ' necesita la ruta ABSOLUTA y su raíz es la vacía (ver la guarda de `CorrectGameRelativePath`).
        Dim filtered As List(Of String)
        Try
            filtered = FilesDictionary_class.GetFilteredKeys(dict_used)
        Catch ex As Exception
            Logger.LogLazy(Function() $"[WM] no se pudo leer el diccionario de mallas: {ex.GetType().Name}: {ex.Message}")
            filtered = Nothing
        End Try
        If filtered Is Nothing OrElse filtered.Count = 0 Then
            MessageBox.Show(owner,
                            "No meshes are indexed yet." & vbCrLf & vbCrLf &
                            "The file dictionary (loose files + BA2/BSA) is still being built, or the game's Data " &
                            "folder is not set. Try again once it finishes.",
                            "Pick the skeleton", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return ""
        End If
        Dim initialKey As String = ""
        Try
            If Not String.IsNullOrEmpty(Directorios.Fallout4data) AndAlso
               Not String.IsNullOrEmpty(Directorios.SkeletonPath) Then
                initialKey = IO.Path.GetRelativePath(Directorios.Fallout4data, Directorios.SkeletonPath)
            End If
        Catch
            initialKey = ""
        End Try
        Using frm As New DictionaryFilePicker_Form(filtered, dict_used.RootPrefix, dict_used.AllowedExtensions, initialKey)
            If frm.ShowDialog(owner) <> DialogResult.OK Then Return ""
            Dim sel = frm.DictionaryPicker_Control1.SelectedKey
            If String.IsNullOrEmpty(sel) Then Return ""
            Return IO.Path.Combine(Directorios.Fallout4data, sel)
        End Using
    End Function

    Private Sub ButtonSkeleton_Click(sender As Object, e As EventArgs) Handles ButtonSkeleton.Click
        Dim elegido = ElegirEsqueletoConPicker(Me)
        If String.IsNullOrEmpty(elegido) Then Return
        Config_App.Current.SkeletonPath = elegido
        SkeletonInstance.Default.LoadFromConfig(True, True)
        preview_Control.WM_RequestReload(cleanTextures:=True)
        Habilita_deshabilita()
        RequestLeeShapes(True)
    End Sub

    Private Sub ButtonSkeleton_DpiChangedAfterParent(sender As Object, e As EventArgs) Handles ButtonSkeleton.DpiChangedAfterParent

    End Sub

    Private Sub CheckBoxRecalculate_CheckedChanged(sender As Object, e As EventArgs) Handles RecalculateNormalsCheck.CheckedChanged
        If _sincronizandoEspejosRender Then Exit Sub   ' ver OnRenderSettingsChanged
        If IsNothing(preview_Control) Then Exit Sub
        preview_Control.Model.RecalculateNormals = RecalculateNormalsCheck.Checked
        Config_App.Current.Setting_RecalculateNormals = RecalculateNormalsCheck.Checked
        preview_Control.WM_RequestReload()
        RequestLeeShapes()
    End Sub

    ''' <summary>Atajo de desarrollo para las vistas de depuracion del shader. Es el MISMO estado que el
    ''' combo "Shader debug view" de la pestana Rendering del Light Rig, que es donde la funcion esta de
    ''' verdad —con nombre, explicacion de que se ve, y en los dos juegos—: esto es solo la via rapida.
    ''' <para>⛔ ESCRIBE LA PROPIEDAD COMPARTIDA, NO EL SHADER DEL JUEGO ACTIVO. Antes hacia
    ''' <c>preview_Control.CurrentShader.Debugmode = N</c>, o sea sobre la INSTANCIA del programa del juego
    ''' activo, y como FO4 y SSE son dos instancias distintas la vista se perdia al cambiar de juego. Hoy
    ''' hay una sola propiedad y las dos vias —teclas y combo— escriben esa. Ver
    ''' <see cref="Shader_Base_Class.DebugView"/>.</para>
    ''' <para>Las teclas siguen la tabla <c>VistasDebug</c> de <c>LightRigForm</c> en orden: F1 = None,
    ''' y de ahi a F6 = normal map crudo.</para></summary>
    Private Sub Wardrobe_Manager_Form_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
#If DEBUG Then
        If e.KeyValue = Keys.F1 Then Shader_Base_Class.DebugView = ShaderDebugView.None
        If e.KeyValue = Keys.F2 Then Shader_Base_Class.DebugView = ShaderDebugView.Normals
        If e.KeyValue = Keys.F3 Then Shader_Base_Class.DebugView = ShaderDebugView.Tangents
        If e.KeyValue = Keys.F4 Then Shader_Base_Class.DebugView = ShaderDebugView.Bitangents
        If e.KeyValue = Keys.F5 Then Shader_Base_Class.DebugView = ShaderDebugView.TbnError
        If e.KeyValue = Keys.F6 Then Shader_Base_Class.DebugView = ShaderDebugView.NormalMap
        preview_Control.updateRequired = True
#End If
    End Sub


    ' ⛔ Calificado: este archivo importa VisualStyleElement, donde `Button` es otra cosa.
    ''' <summary>Ojo abierto o cerrado segun el panel este visible o plegado.</summary>
    ''' <remarks>⛔ Por CLAVE y no por indice. Antes era <c>ImageIndex = 14/15</c> contra el ImageList
    ''' propio de este formulario. Los iconos ahora salen del ImageList compartido
    ''' <c>IconsSmall</c> de <see cref="FO4_Base_Library.IconFormBase"/>, donde el orden es otro —y
    ''' encima se corre solo con agregar un PNG a Resources\Icons— asi que un indice hardcodeado
    ''' pintaria cualquier cosa sin que nada falle.</remarks>
    Private Shared Sub Ojo(boton As System.Windows.Forms.Button, plegado As Boolean)
        boton.ImageKey = If(plegado, "LayerVisibleOff", "LayerVisibleOn")
    End Sub

    Private Sub Button5_Click_1(sender As Object, e As EventArgs) Handles ButtonRightPanel.Click
        Split_Principal2.Panel2Collapsed = Not Split_Principal2.Panel2Collapsed
        Ojo(ButtonRightPanel, Split_Principal2.Panel2Collapsed)
    End Sub

    Private Sub Button6_Click(sender As Object, e As EventArgs) Handles ButtonLeftPanel.Click
        SplitPrincipal_1.Panel1Collapsed = Not SplitPrincipal_1.Panel1Collapsed
        Ojo(ButtonLeftPanel, SplitPrincipal_1.Panel1Collapsed)
    End Sub

    Private _Sourcesort As Integer = 0
    Private Sub ListViewSources_ColumnClick(sender As Object, e As ColumnClickEventArgs) Handles ListViewSources.ColumnClick
        If e.Column = _Sourcesort Then
            If ListViewSources.Sorting = SortOrder.Ascending Then
                ListViewSources.Sorting = SortOrder.Descending
            Else
                ListViewSources.Sorting = SortOrder.Ascending
            End If
        Else
            ' Nueva columna: ordenar ascendente por defecto
            _Sourcesort = e.Column
            ListViewSources.Sorting = SortOrder.Ascending
        End If
        ListViewSources.Columns(0).Text = "Name"
        ListViewSources.Columns(1).Text = "Description"
        ListViewSources.Columns(2).Text = "File"
        ListViewSources.Columns(_Sourcesort).Text += IIf(ListViewSources.Sorting = SortOrder.Ascending, " (↓)", " (↑)")
        ' Asignar el comparador y ordenar
        ListViewSources.ListViewItemSorter = New ListViewItemComparer(e.Column, ListViewSources.Sorting)
        ListViewSources.SuspendLayout()
        ListViewSources.Sort()
        ListViewSources.ResumeLayout()

    End Sub

    Private _TargetSort As Integer = 0
    Private Sub ListViewTargets_ColumnClick(sender As Object, e As ColumnClickEventArgs) Handles ListViewTargets.ColumnClick
        If e.Column = _TargetSort Then
            If ListViewTargets.Sorting = SortOrder.Ascending Then
                ListViewTargets.Sorting = SortOrder.Descending
            Else
                ListViewTargets.Sorting = SortOrder.Ascending
            End If
        Else
            ' Nueva columna: ordenar ascendente por defecto
            _TargetSort = e.Column
            ListViewTargets.Sorting = SortOrder.Ascending
        End If
        ListViewTargets.Columns(0).Text = "Name"
        ListViewTargets.Columns(1).Text = "Description"
        ListViewTargets.Columns(2).Text = "File"
        ListViewTargets.Columns(_TargetSort).Text += IIf(ListViewTargets.Sorting = SortOrder.Ascending, " (↓)", " (↑)")
        ' Asignar el comparador y ordenar
        ListViewTargets.ListViewItemSorter = New ListViewItemComparer(e.Column, ListViewTargets.Sorting)
        ListViewTargets.SuspendLayout()
        ListViewTargets.Sort()
        ListViewTargets.ResumeLayout()
    End Sub

    ' Comparador personalizado
    Public Class ListViewItemComparer
        Implements IComparer

        Private ReadOnly col As Integer
        Private ReadOnly order As SortOrder

        Public Sub New(column As Integer, order As SortOrder)
            Me.col = column
            Me.order = order
        End Sub

        Public Function ComparerForListview(x As Object, y As Object) As Integer Implements IComparer.Compare
            Dim itemX As String = DirectCast(x, ListViewItem).SubItems(col).Text
            Dim itemY As String = DirectCast(y, ListViewItem).SubItems(col).Text

            Dim compareResult As Integer

            ' Intentar comparar como n�mero
            ' Comparar como texto
            compareResult = String.Compare(itemX, itemY)

            If order = SortOrder.Descending Then
                compareResult = -compareResult
            End If

            Return compareResult
        End Function
    End Class

    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles ButtonLightRigSettings.Click
        ' S5 F4.6: la casilla "Render hidden segments" esta habilitada en las tres apps (D-S5-3); su default lo declara Form_Load.
        ' ⛔ Using: ShowDialog NO dispone el form. Sin esto, cada apertura del dialogo compartido filtra
        ' los handles de una pestana entera de NUD, sliders y swatches; el Finally solo saca handlers.
        ' rev-98: every view of WM is a loose piece (D-S5-19): the dialog's box is the loose class's.
        Using lightfirn As New LightRigForm(HiddenSegmentsView.Loose)
            ' shadows v3 §10.5 #8: the active view's size, for the memory notice's line of the visibility target (and Skyrim SE's AO intermediate)
            If preview_Control IsNot Nothing Then lightfirn.ActiveViewSize = preview_Control.ClientSize
            AddHandler lightfirn.LightsChanged, AddressOf OnLightRigChanged
            AddHandler lightfirn.RenderSettingsChanged, AddressOf OnRenderSettingsChanged
            AddHandler lightfirn.GlowCutoffChanged, AddressOf OnGlowCutoffChanged
            Try
                lightfirn.ShowDialog(Me)
            Finally
                RemoveHandler lightfirn.LightsChanged, AddressOf OnLightRigChanged
                RemoveHandler lightfirn.RenderSettingsChanged, AddressOf OnRenderSettingsChanged
                RemoveHandler lightfirn.GlowCutoffChanged, AddressOf OnGlowCutoffChanged
            End Try
        End Using
    End Sub

    Private Sub OnGlowCutoffChanged()
        If preview_Control IsNot Nothing AndAlso Not preview_Control.IsDisposed Then preview_Control.FrameForGlowCutoff()
    End Sub

    ''' <summary>La pestana Rendering toca cosas que NO se arreglan repintando (recalculo de normales,
    ''' welding, skinning): hay que re-correr el pipeline con la geometria marcada sucia.</summary>
    Private Sub OnRenderSettingsChanged()
        If preview_Control Is Nothing OrElse preview_Control.IsDisposed Then Return

        ' ⛔ DOS DE ESTOS AJUSTES TIENEN ESPEJO EN LA BARRA PRINCIPAL, y hay que re-sincronizarlos igual
        ' que se hace al volver de Config_Form. Sin esto: el usuario apaga "Recalculate normals" en el
        ' dialogo, la casilla de la barra sigue tildada, y al clickearla para PRENDERLA el handler escribe
        ' False otra vez —pide ON y obtiene OFF, con un Clean+RequestLeeShapes de regalo— y necesita dos
        ' clicks para llegar a donde queria.
        ' La bandera evita que los handlers de esas casillas re-escriban la config y disparen su propia
        ' recarga: abajo va una sola, la de la libreria.
        _sincronizandoEspejosRender = True
        Try
            SingleBoneCheck.Checked = Config_App.Current.Setting_SingleBoneSkinning
            RecalculateNormalsCheck.Checked = Config_App.Current.Setting_RecalculateNormals
            ' Efecto lateral propio del handler de SingleBoneCheck, que la bandera acaba de saltear.
            ComboBoxPoses.Enabled = Not SingleBoneCheck.Checked
        Finally
            _sincronizandoEspejosRender = False
        End Try

        ' Toda la logica vive en la libreria: los ajustes de render estan duplicados como estado del
        ' PreviewModel y del Floor, y sin empujarlos la casilla no hace nada visible.
        preview_Control.ApplyRenderSettingsFromConfig()
    End Sub

    ''' <summary>True mientras <see cref="OnRenderSettingsChanged"/> copia la config a las casillas
    ''' espejo de la barra principal, para que sus handlers no vuelvan a escribir la config ni disparen
    ''' una segunda recarga de shapes.</summary>
    Private _sincronizandoEspejosRender As Boolean

    Private Sub OnLightRigChanged()
        If preview_Control IsNot Nothing AndAlso Not preview_Control.IsDisposed Then
            preview_Control.updateRequired = True
            preview_Control.Update()
        End If
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged_1(sender As Object, e As EventArgs) Handles ComboBoxSize.SelectedIndexChanged
        ' ⛔ EL GUARD MIRABA EL COMBO EQUIVOCADO: preguntaba por `ComboBoxPresets`, así que la talla sólo
        ' se persistía si además había un preset elegido. Son dos ajustes sin relación. Sin preset, el
        ' usuario cambiaba la talla, la veía aplicarse —el re-render de abajo corre igual, fuera del
        ' `If`— y al reabrir la app volvía la anterior.
        If ComboBoxSize.SelectedIndex <> -1 Then
            WM_Config.Current.Bodytipe = ComboBoxSize.SelectedIndex
        End If
        RequestLeeShapes()
    End Sub

    Private Sub DeepAnalize_check_CheckedChanged(sender As Object, e As EventArgs) Handles DeepAnalize_check.CheckedChanged
        CheckBoxFixUncloned.Enabled = CloneMaterialsCheck.Checked AndAlso DeepAnalize_check.Checked
    End Sub
End Class



