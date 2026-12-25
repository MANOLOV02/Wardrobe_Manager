' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Xml

''' <summary>
''' Conform Sliders form: copies slider morphs from a source shape onto a target shape
''' by projecting each target vertex onto the source surface and barycentric-interpolating
''' the deltas (higher quality than k-nearest approaches, no gaps).
''' Source shape is selected in the form; target shape is passed at construction.
''' </summary>
Public Class Conform_Form

    Private ReadOnly _sliderSet As SliderSet_Class
    Private ReadOnly _targetShape As Shape_class
    Public Event Apply_Conformed(frm As Conform_Form)
    Private _cts As CancellationTokenSource = Nothing

    Private Enum RunState
        Ready
        Running
        Done
    End Enum
    Private _state As RunState = RunState.Ready
    Private _results As List(Of ConformHelper.ConformResult) = Nothing
    Private _overwriteAtApply As Boolean = False

    Public Sub New(sliderSet As SliderSet_Class, targetShape As Shape_class)
        _sliderSet = sliderSet
        _targetShape = targetShape
        InitializeComponent()
        PopulateControls()
    End Sub

    Private Sub PopulateControls()
        cboSource.Items.Clear()
        For Each shap In _sliderSet.Shapes
            If shap IsNot _targetShape Then
                cboSource.Items.Add(shap.Target)
            End If
        Next
        If cboSource.Items.Count > 0 Then cboSource.SelectedIndex = 0

        clbSliders.Items.Clear()
        For Each slid In _sliderSet.Sliders
            clbSliders.Items.Add(slid.Nombre, True)
        Next

        If cboSource.Items.Count = 0 Then
            btnAction.Enabled = False
            lblStatus.Text = "No other shapes available as source."
            lblStatus.ForeColor = Color.DarkRed
        End If
    End Sub

    Private Sub btnSelectAll_Click(sender As Object, e As EventArgs) Handles btnSelectAll.Click
        For i = 0 To clbSliders.Items.Count - 1
            clbSliders.SetItemChecked(i, True)
        Next
    End Sub

    Private Sub btnSelectNone_Click(sender As Object, e As EventArgs) Handles btnSelectNone.Click
        For i = 0 To clbSliders.Items.Count - 1
            clbSliders.SetItemChecked(i, False)
        Next
    End Sub

    Private Sub btnAction_Click(sender As Object, e As EventArgs) Handles btnAction.Click
        Select Case _state
            Case RunState.Running
                _cts?.Cancel()
            Case Else
                StartComputation()
        End Select
    End Sub

    Private Async Sub StartComputation()
        Dim sourceShapeName = TryCast(cboSource.SelectedItem, String)
        If String.IsNullOrEmpty(sourceShapeName) Then Exit Sub

        Dim checkedSliders As New List(Of String)
        For i = 0 To clbSliders.Items.Count - 1
            If clbSliders.GetItemChecked(i) Then
                checkedSliders.Add(TryCast(clbSliders.Items(i), String))
            End If
        Next
        If checkedSliders.Count = 0 Then
            MsgBox("Select at least one slider.", vbInformation, "Conform")
            Exit Sub
        End If

        Dim settings As New ConformHelper.ConformSettings With {
            .SearchRadius = CSng(nudSearchRadius.Value),
            .AxisX = chkAxisX.Checked,
            .AxisY = chkAxisY.Checked,
            .AxisZ = chkAxisZ.Checked,
            .Overwrite = chkOverwrite.Checked
        }
        _overwriteAtApply = chkOverwrite.Checked

        _cts?.Dispose()
        _cts = New CancellationTokenSource()
        ' Capture this run's CTS locally so the Finally disposes exactly the instance the background
        ' work (with its Parallel.For bound to the token) used — not the field, which a later Start
        ' may have replaced.
        Dim runCts = _cts
        _state = RunState.Running
        _results = Nothing
        btnAction.Text = "Cancel"
        SetControlsEnabled(False)
        progressBar1.Value = 0
        lblStatus.ForeColor = SystemColors.GrayText
        lblStatus.Text = "Loading shape data..."

        Dim progress As IProgress(Of Integer) = New Progress(Of Integer)(Sub(pct)
                                                                             If Me.IsDisposed Then Return
                                                                             progressBar1.Value = Math.Min(pct, 100)
                                                                             lblStatus.Text = $"Processing... {pct}%"
                                                                         End Sub)

        Dim token = _cts.Token
        Dim sliderSet = _sliderSet
        Dim targetShape = _targetShape
        btnApply.Enabled = False
        Try
            _results = Await Task.Run(
                Function()
                    If Not OSP_Project_Class.Load_and_Check_Shapedata(sliderSet, False) Then
                        Throw New InvalidOperationException("Could not load shape data for the project.")
                    End If

                    Dim sourceShape = sliderSet.Shapes.FirstOrDefault(
                        Function(s) s.Target.Equals(sourceShapeName, StringComparison.OrdinalIgnoreCase))
                    If sourceShape Is Nothing OrElse sourceShape.RelatedNifShape Is Nothing Then
                        Throw New InvalidOperationException($"Source shape '{sourceShapeName}' not found or has no NIF data.")
                    End If
                    If targetShape.RelatedNifShape Is Nothing Then
                        Throw New InvalidOperationException("Target shape has no NIF data.")
                    End If

                    ' pre-S7 paso 14 (decisions of the user of 16-dic: the reference is the game): ComputeConform casts rays from the target
                    ' to the source's surface, so both are compared WHERE THE GAME DRAWS THEM - each vertex by its own shape's palettes
                    ' (EspacioDeShape.PosicionesDibujadas), the source's deltas too - and the deltas found go back to the target's coordinates
                    ' vertex by vertex (DeltaDesdeElDibujo). No shape is modified.
                    Dim espacios = EspacioDeShape.EspaciosDibujados({targetShape, sourceShape}, sliderSet)
                    Dim espT = espacios(targetShape), espS = espacios(sourceShape)

                    ' Polymorphic via adapter (works for BSTriShape and NiTriShape families).
                    Dim srcGeom = sourceShape.IR_Geometry
                    Dim srcPosRaw = srcGeom.GetVertexPositions()
                    If srcPosRaw Is Nothing OrElse srcPosRaw.Count = 0 Then
                        Throw New InvalidOperationException("Source shape has no vertex positions.")
                    End If
                    Dim srcDib = EspacioDeShape.PosicionesDibujadas(espS, srcPosRaw)
                    Dim srcPos(srcPosRaw.Count - 1) As Vector3
                    For i = 0 To srcPosRaw.Count - 1
                        srcPos(i) = New Vector3(srcDib(i).X, srcDib(i).Y, srcDib(i).Z)
                    Next

                    Dim sourceTris = srcGeom.GetTriangles()
                    If sourceTris Is Nothing OrElse sourceTris.Count = 0 Then
                        Throw New InvalidOperationException("Source shape has no triangles.")
                    End If

                    Dim tgtGeom = targetShape.IR_Geometry
                    Dim tgtPosRaw = tgtGeom.GetVertexPositions()
                    If tgtPosRaw Is Nothing OrElse tgtPosRaw.Count = 0 Then
                        Throw New InvalidOperationException("Target shape has no vertex positions.")
                    End If
                    Dim tgtDib = EspacioDeShape.PosicionesDibujadas(espT, tgtPosRaw)
                    Dim tgtPos(tgtPosRaw.Count - 1) As Vector3
                    For i = 0 To tgtPosRaw.Count - 1
                        tgtPos(i) = New Vector3(tgtDib(i).X, tgtDib(i).Y, tgtDib(i).Z)
                    Next

                    ' Build per-slider delta dictionaries from source OSD
                    Dim sliderDeltaList As New List(Of (SliderName As String, Deltas As Dictionary(Of Integer, Vector3)))
                    For Each sliderName In checkedSliders
                        token.ThrowIfCancellationRequested()
                        Dim slider = sliderSet.Sliders.FirstOrDefault(
                            Function(s) s.Nombre.Equals(sliderName, StringComparison.OrdinalIgnoreCase))
                        If slider Is Nothing Then Continue For

                        Dim dat = slider.Datas.FirstOrDefault(
                            Function(d) d.Target.Equals(sourceShape.Target, StringComparison.OrdinalIgnoreCase) AndAlso d.Islocal)
                        If dat Is Nothing Then
                            dat = slider.Datas.FirstOrDefault(
                                Function(d) d.Target.Equals(sourceShape.Target, StringComparison.OrdinalIgnoreCase))
                        End If
                        If dat Is Nothing Then Continue For

                        Dim block = dat.RelatedOSDBlocks.FirstOrDefault()
                        If block Is Nothing OrElse block.DataDiff.Count = 0 Then Continue For

                        Dim deltaDict As New Dictionary(Of Integer, Vector3)(block.DataDiff.Count)
                        For Each diff In block.DataDiff
                            Dim dd = EspacioDeShape.DeltaHaciaElDibujo(espS, diff.Index, New System.Numerics.Vector3(diff.X, diff.Y, diff.Z))
                            deltaDict(diff.Index) = New Vector3(dd.X, dd.Y, dd.Z)
                        Next
                        sliderDeltaList.Add((sliderName, deltaDict))
                    Next

                    If sliderDeltaList.Count = 0 Then
                        Throw New InvalidOperationException("No slider data found on source shape for the selected sliders.")
                    End If

                    ' WM-013: pass the source geometry instance as the BVH cache key so a re-run that
                    ' only changed axis/radius reuses the BVH instead of rebuilding it.
                    Dim resultados = ConformHelper.ComputeConform(srcPos, sourceTris, sliderDeltaList, tgtPos, settings, progress, token, sourceCacheKey:=ClaveDelBvh(srcGeom))
                    ' the deltas found in the drawn space, to the target's coordinates
                    For Each res In resultados
                        For Each d In res.Deltas
                            Dim q = EspacioDeShape.DeltaDesdeElDibujo(espT, d.Index, New System.Numerics.Vector3(d.X, d.Y, d.Z))
                            d.X = q.X : d.Y = q.Y : d.Z = q.Z
                        Next
                    Next
                    Return resultados
                End Function)

            Dim totalDeltas = _results.Sum(Function(r) r.Deltas.Count)
            progressBar1.Value = 100
            lblStatus.Text = $"Done: {_results.Count} slider(s), {totalDeltas} vertex deltas."
            lblStatus.ForeColor = If(totalDeltas > 0, Color.DarkGreen, SystemColors.GrayText)
            _state = RunState.Done
            btnApply.Enabled = True
            btnAction.Text = "Start"

        Catch ex As OperationCanceledException
            progressBar1.Value = 0
            lblStatus.Text = "Cancelled."
            lblStatus.ForeColor = SystemColors.GrayText
            _state = RunState.Ready
            btnAction.Text = "Start"

        Catch ex As Exception
            lblStatus.Text = $"Error: {ex.Message}"
            lblStatus.ForeColor = Color.DarkRed
            _state = RunState.Ready
            btnAction.Text = "Start"
            btnApply.Enabled = False
        Finally
            SetControlsEnabled(True)
            ' The awaited task (including its Parallel.For bound to the token) has completed by the
            ' time we reach Finally, so disposing the CTS here is safe — and it can no longer race
            ' the background work the way OnFormClosing's old Cancel+Dispose did.
            runCts.Dispose()
        End Try
    End Sub

    ' pre-S7 paso 14: the source BVH is built over the DRAWN positions, which depend on the source geometry and on the rig the palettes are
    ' taken from (EspacioDeShape.EspaciosDibujados): the cache key (WM-013) is one object per (geometry, loaded skeleton), so a rig change
    ' rebuilds it.
    Private Shared ReadOnly _claveBvh As New System.Runtime.CompilerServices.ConditionalWeakTable(Of Object, Tuple(Of Object, Object))

    Private Shared Function ClaveDelBvh(geom As Object) As Object
        Dim rig As Object = If(FO4_Base_Library.SkeletonInstance.Default.HasSkeleton, CObj(FO4_Base_Library.SkeletonInstance.Default.Skeleton), Nothing)
        SyncLock _claveBvh
            Dim t As Tuple(Of Object, Object) = Nothing
            If _claveBvh.TryGetValue(geom, t) AndAlso ReferenceEquals(t.Item1, rig) Then Return t.Item2
            Dim k As New Object()
            _claveBvh.AddOrUpdate(geom, Tuple.Create(rig, k))
            Return k
        End SyncLock
    End Function

    Private Sub SetControlsEnabled(enabled As Boolean)
        btnClose.Enabled = enabled
        cboSource.Enabled = enabled
        clbSliders.Enabled = enabled
        btnSelectAll.Enabled = enabled
        btnSelectNone.Enabled = enabled
        nudSearchRadius.Enabled = enabled
        chkAxisX.Enabled = enabled
        chkAxisY.Enabled = enabled
        chkAxisZ.Enabled = enabled
        chkOverwrite.Enabled = enabled
    End Sub

    Private Sub ApplyAndSave()
        If _results Is Nothing OrElse _results.Count = 0 Then Exit Sub
        ConformHelper.ApplyConformResults(_results, _targetShape, _sliderSet, _overwriteAtApply)
        _sliderSet.InvalidateAllLookupCaches()
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        ' Request cancellation only. The CTS is disposed in StartComputation's Finally AFTER the
        ' awaited work (with its Parallel.For bound to the token) finishes — disposing it here would
        ' race the still-running work. If a prior run already completed and disposed this CTS,
        ' Cancel() can throw ObjectDisposedException — harmless at close time.
        Try
            _cts?.Cancel()
        Catch ex As ObjectDisposedException
        End Try
        MyBase.OnFormClosing(e)
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles btnApply.Click
        ApplyAndSave()
        RaiseEvent Apply_Conformed(Me)
        btnApply.Enabled = False
    End Sub
End Class
