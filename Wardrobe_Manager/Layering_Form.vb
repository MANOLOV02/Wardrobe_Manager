' Version Uploaded of Wardrobe 3.2.0
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>
''' Capas y oclusion: el usuario ordena las prendas, elige cuales se cambian y cuales tapan, y la herramienta pasa por debajo lo que asoma y saca lo que no se ve.
''' Reemplaza a Mask Occluded (26-dic-2026): con una sola prenda en «Change» y el resultado como mascara de vertices hace lo que hacia aquella, con
''' todos sus ajustes. Trabaja sobre una copia en memoria (<see cref="LayeringSession"/>): cancelar no toca el proyecto del editor.
''' </summary>
Public Class Layering_Form

    Private ReadOnly _proyecto As SliderSet_Class
    Private ReadOnly _preset As SlidersPreset_Class
    Private ReadOnly _peso As WM_Config.SliderSize
    Private ReadOnly _recalculaNormales As Boolean
    ''' <summary>La forma que estaba elegida en el editor: queda seleccionada en la lista.</summary>
    Private ReadOnly _elegidaEnElEditor As String
    Private WithEvents Preview As PreviewControl = Nothing
    Private _sesion As LayeringSession
    Private _cts As CancellationTokenSource = Nothing
    ''' <summary>Lo que se ve es el resultado de lo que dicen los controles.</summary>
    Private _hayResultado As Boolean = False
    Private _llenando As Boolean = True
    Private _cerrarAlTerminar As Boolean = False
    ''' <summary>La sesion esta dibujando (espera las texturas): los controles quedan apagados y la ventana no se cierra hasta que termine.</summary>
    Private _dibujando As Boolean = False

    Public Sub New(proyecto As SliderSet_Class, elegida As String, preset As SlidersPreset_Class, peso As WM_Config.SliderSize, recalculaNormales As Boolean)
        _proyecto = proyecto
        _elegidaEnElEditor = elegida
        _preset = preset
        _peso = peso
        _recalculaNormales = recalculaNormales
        InitializeComponent()
        cboTapado.Items.AddRange({"Remove them with a zap slider", "Mark them as a vertex mask", "Leave them"})
        cboTapado.SelectedIndex = 0
        cboPreset.Items.Add($"{preset.Name} (as in the editor)")
        cboPreset.Items.AddRange(WM_SliderPresets.Presets.Keys.Order().ToArray())
        cboPreset.SelectedIndex = 0
        cboPose.Items.Add("No pose")
        cboPose.Items.AddRange(WM_SliderPresets.Poses.Where(Function(p) p.Value.Source <> Poses_class.Pose_Source_Enum.None).Select(Function(p) CObj(p.Key)).ToArray())
        cboPose.SelectedIndex = 0
        PonOpciones(WM_Config.Current.Layering)
    End Sub

    ''' <summary>Pone el resultado aceptado en el proyecto del editor.</summary>
    Friend Sub AplicarEn(proyecto As SliderSet_Class)
        _sesion.AplicarEn(proyecto)
    End Sub

    ''' <summary>El preset que se eligio aca, si no es el del editor: el resultado vale para ese.</summary>
    Friend ReadOnly Property OtroPreset As String
        Get
            Return If(cboPreset.SelectedIndex > 0, CStr(cboPreset.SelectedItem), Nothing)
        End Get
    End Property

    Private Async Sub Layering_Form_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        Preview = New PreviewControl With {.Dock = DockStyle.Fill, .FitsWholeEffects = True}            ' the pieces are read here: whole, whatever they are drawn with
        Preview.Intent.DrawEngineSkippedForEditing = True
        pnlPreview.Controls.Add(Preview)
        Preview.Model.SingleBoneSkinning = False      ' las prendas se miden con todos sus huesos
        Preview.Model.RecalculateNormals = _recalculaNormales
        Preview.AllowMask = False
        Application.DoEvents()
        _dibujando = True
        Try
            _sesion = New LayeringSession(_proyecto, _preset, _peso, Preview)
            Await _sesion.Muestra(Nothing, True)
            For Each s In _sesion.Candidatas()
                Dim papel = _sesion.PapelAlAbrir(s.Target)
                Dim i = grilla.Rows.Add(papel.Capa, s.Target, papel.Cambia, papel.Tapa, papel.Oculta, "")
                grilla.Rows(i).Tag = ComoLaDibuja(s.Target)
            Next
            Ordena()
            Oculta()
            For Each f As DataGridViewRow In grilla.Rows
                f.Selected = String.Equals(Nombre(f), _elegidaEnElEditor, StringComparison.OrdinalIgnoreCase)
            Next
            EstadoInicial()
        Catch ex As Exception
            Logger.LogLazy(Function() "[LAYERING] open: " & ex.ToString())
            _sesion = Nothing
            Estado("This project could not be opened here: " & ex.Message, True)
        Finally
            _dibujando = False
        End Try
        _llenando = False
        If CierraSiPidieron() Then Return
        Habilita()
        MuestraDetalle()
    End Sub

    ''' <summary>Con que ley la dibuja el juego (MaterialData.EngineColourCoverage, la misma que leen las cuentas): dice que tapa y que no.</summary>
    Private Function ComoLaDibuja(target As String) As String
        Dim m = _sesion.MallaDe(target)
        If m Is Nothing Then Return "Not in the preview"
        Dim mat = m.MeshData.Material
        Dim texto = "Opaque: covers everything behind it"
        If mat IsNot Nothing AndAlso mat.MaterialBase IsNot Nothing Then
            Dim c = mat.EngineColourCoverage(Config_App.Current.Game = Config_App.Game_Enum.Skyrim)
            If Not c.Drawn Then
                texto = "The game does not draw it: it covers nothing"
            ElseIf c.Blend Then
                texto = "See-through: covers as much as the game lets it"
            ElseIf (c.InPrepass AndAlso c.Prepass.Discards) OrElse c.Colour.Discards Then
                texto = "With holes: the solid parts cover, the holes do not"
            End If
            If c.Drawn AndAlso ((c.Colour.Discards AndAlso c.Colour.Unknown IsNot Nothing) OrElse (c.Blend AndAlso c.BlendSource.Unknown IsNot Nothing)) Then
                texto &= " (its transparency cannot be read here: it does not cover there)"
            End If
            If mat.MaterialBase.Decal Then texto &= ", decal"
        End If
        Return $"{texto}. {If(m.MeshData.Meshgeometry.Indices Is Nothing, 0, m.MeshData.Meshgeometry.Indices.Length \ 3):N0} triangles."
    End Function

    Private Sub Estado(texto As String, Optional esError As Boolean = False)
        lblEstado.Text = texto
        lblEstado.ForeColor = If(esError, Color.DarkRed, SystemColors.ControlText)
    End Sub

    Private Sub EstadoInicial()
        If grilla.Rows.Count = 0 Then
            Estado($"No garment to arrange: {_sesion.MotivoSinCandidatas}.")
        ElseIf CapaMaxima() = 1 Then
            Estado("Everything is on one layer. Select the garments worn on top and press Outward to put them above the rest.")
        Else
            Estado("Press Calculate to see the result.")
        End If
    End Sub

    ' ─── La lista: orden y papeles ───────────────────────────────────────────

    Private Shared Function Nombre(f As DataGridViewRow) As String
        Return CStr(f.Cells(1).Value)
    End Function

    Private Property Capa(f As DataGridViewRow) As Integer
        Get
            Return CInt(f.Cells(colCapa.Index).Value)
        End Get
        Set(value As Integer)
            f.Cells(colCapa.Index).Value = value
        End Set
    End Property

    Private Function Filas() As IEnumerable(Of DataGridViewRow)
        Return grilla.Rows.Cast(Of DataGridViewRow)()
    End Function

    Private Function CapaMaxima() As Integer
        Return Filas().Select(Function(f) Capa(f)).DefaultIfEmpty(1).Max()
    End Function

    Private Function Papeles() As Dictionary(Of String, LayeringSession.Papel)
        Return Filas().ToDictionary(Function(f) Nombre(f), Function(f) New LayeringSession.Papel With {
            .Capa = Capa(f), .Cambia = CBool(f.Cells(colCambia.Index).Value), .Tapa = CBool(f.Cells(colTapa.Index).Value),
            .Oculta = CBool(f.Cells(colOculta.Index).Value)}, StringComparer.OrdinalIgnoreCase)
    End Function

    ''' <summary>Las que tienen Hide no se dibujan ni participan.</summary>
    Private Sub Oculta()
        For Each f In Filas()
            f.DefaultCellStyle.ForeColor = If(CBool(f.Cells(colOculta.Index).Value), SystemColors.GrayText, SystemColors.ControlText)
        Next
        _sesion.Oculta(Filas().Where(Function(f) CBool(f.Cells(colOculta.Index).Value)).Select(Function(f) Nombre(f)))
    End Sub

    ''' <summary>Las capas quedan 1..n sin huecos, la de mas afuera arriba, y cada capa se distingue de la vecina por el fondo.</summary>
    Private Sub Ordena()
        Dim elegidas = grilla.SelectedRows.Cast(Of DataGridViewRow)().ToList()
        Dim numeros = Filas().Select(Function(f) Capa(f)).Distinct().OrderBy(Function(c) c).ToList()
        For Each f In Filas().ToList()
            Capa(f) = numeros.IndexOf(Capa(f)) + 1
        Next
        Dim orden = Filas().OrderByDescending(Function(f) Capa(f)).ToArray()
        If Not orden.SequenceEqual(Filas()) Then
            grilla.Rows.Clear()
            grilla.Rows.AddRange(orden)
        End If
        For Each f In orden
            f.DefaultCellStyle.BackColor = If(Capa(f) Mod 2 = 1, SystemColors.Window, Color.FromArgb(232, 240, 250))
        Next
        grilla.ClearSelection()
        For Each f In elegidas
            f.Selected = True
        Next
    End Sub

    ''' <summary>Reacomoda las capas y avisa que el resultado ya no vale.</summary>
    Private Sub CambiaCapas(accion As Action(Of List(Of DataGridViewRow)))
        Dim elegidas = grilla.SelectedRows.Cast(Of DataGridViewRow)().ToList()
        If elegidas.Count = 0 Then Return
        _llenando = True
        ' Lugar entre dos capas para meter una nueva.
        For Each f In Filas()
            Capa(f) *= 2
        Next
        accion(elegidas)
        Ordena()
        _llenando = False
        Invalida()
    End Sub

    ''' <summary>Las elegidas pasan un lugar para afuera (<paramref name="sentido"/> 1) o para adentro (-1): si son parte de una capa, salen a una propia al
    ''' lado; si ya son la capa entera, pasan del otro lado de la siguiente.</summary>
    Private Sub Mueve(sentido As Integer)
        CambiaCapas(
            Sub(elegidas)
                Dim borde = If(sentido > 0, elegidas.Max(Function(f) Capa(f)), elegidas.Min(Function(f) Capa(f)))
                Dim quedan = Filas().Any(Function(f) Capa(f) = borde AndAlso Not elegidas.Contains(f))
                For Each f In elegidas
                    Capa(f) = borde + sentido * If(quedan, 1, 3)
                Next
            End Sub)
    End Sub

    Private Sub btnAfuera_Click(sender As Object, e As EventArgs) Handles btnAfuera.Click
        Mueve(1)
    End Sub

    Private Sub btnAdentro_Click(sender As Object, e As EventArgs) Handles btnAdentro.Click
        Mueve(-1)
    End Sub

    Private Sub btnJunta_Click(sender As Object, e As EventArgs) Handles btnJunta.Click
        CambiaCapas(
            Sub(elegidas)
                Dim c = elegidas.Max(Function(f) Capa(f))
                For Each f In elegidas
                    Capa(f) = c
                Next
            End Sub)
    End Sub

    Private Sub PonCambian(cual As Func(Of DataGridViewRow, Boolean))
        _llenando = True
        For Each f In Filas()
            f.Cells(colCambia.Index).Value = cual(f)
        Next
        _llenando = False
        Invalida()
    End Sub

    Private Sub btnTodas_Click(sender As Object, e As EventArgs) Handles btnTodas.Click
        PonCambian(Function(f) True)
    End Sub

    Private Sub btnSoloElegidas_Click(sender As Object, e As EventArgs) Handles btnSoloElegidas.Click
        If grilla.SelectedRows.Count > 0 Then PonCambian(Function(f) f.Selected)
    End Sub

    ' Arrastrar: soltar SOBRE una prenda la pone en su capa; entre dos, en una capa propia en ese lugar.
    Private _arrastreDesde As Point = Point.Empty
    Private _destino As (Fila As Integer, Donde As Integer) = (-1, 0)      ' Donde: -1 arriba de la fila, 0 sobre ella, 1 debajo

    Private Sub grilla_MouseDown(sender As Object, e As MouseEventArgs) Handles grilla.MouseDown
        Dim h = grilla.HitTest(e.X, e.Y)
        _arrastreDesde = If(e.Button = MouseButtons.Left AndAlso h.RowIndex >= 0 AndAlso h.ColumnIndex <= colForma.Index, e.Location, Point.Empty)
    End Sub

    Private Sub grilla_MouseMove(sender As Object, e As MouseEventArgs) Handles grilla.MouseMove
        If e.Button <> MouseButtons.Left OrElse _arrastreDesde = Point.Empty Then Return
        If Math.Abs(e.X - _arrastreDesde.X) < SystemInformation.DragSize.Width AndAlso Math.Abs(e.Y - _arrastreDesde.Y) < SystemInformation.DragSize.Height Then Return
        Dim h = grilla.HitTest(_arrastreDesde.X, _arrastreDesde.Y)
        _arrastreDesde = Point.Empty
        If h.RowIndex < 0 Then Return
        If Not grilla.Rows(h.RowIndex).Selected Then
            grilla.ClearSelection()
            grilla.Rows(h.RowIndex).Selected = True
        End If
        grilla.DoDragDrop(grilla.SelectedRows.Cast(Of DataGridViewRow)().ToList(), DragDropEffects.Move)
        PonDestino((-1, 0))
    End Sub

    Private Sub PonDestino(d As (Fila As Integer, Donde As Integer))
        If d.Fila = _destino.Fila AndAlso d.Donde = _destino.Donde Then Return
        _destino = d
        grilla.Invalidate()
    End Sub

    Private Sub grilla_DragOver(sender As Object, e As DragEventArgs) Handles grilla.DragOver
        Dim p = grilla.PointToClient(New Point(e.X, e.Y))
        Dim h = grilla.HitTest(p.X, p.Y)
        If h.RowIndex < 0 Then
            Dim ultima = grilla.Rows.Count - 1
            If ultima < 0 OrElse p.Y < grilla.ColumnHeadersHeight Then
                e.Effect = DragDropEffects.None
                PonDestino((-1, 0))
                Return
            End If
            e.Effect = DragDropEffects.Move
            PonDestino((ultima, 1))
            Return
        End If
        Dim r = grilla.GetRowDisplayRectangle(h.RowIndex, False)
        e.Effect = DragDropEffects.Move
        PonDestino((h.RowIndex, If(p.Y < r.Top + r.Height \ 4, -1, If(p.Y > r.Bottom - r.Height \ 4, 1, 0))))
    End Sub

    Private Sub grilla_DragLeave(sender As Object, e As EventArgs) Handles grilla.DragLeave
        PonDestino((-1, 0))
    End Sub

    Private Sub grilla_DragDrop(sender As Object, e As DragEventArgs) Handles grilla.DragDrop
        If _destino.Fila < 0 Then Return
        Dim objetivo = grilla.Rows(_destino.Fila)
        Dim donde = _destino.Donde
        CambiaCapas(
            Sub(elegidas)
                Dim c = Capa(objetivo) - donde
                For Each f In elegidas
                    Capa(f) = c
                Next
            End Sub)
    End Sub

    Private Sub grilla_RowPostPaint(sender As Object, e As DataGridViewRowPostPaintEventArgs) Handles grilla.RowPostPaint
        If e.RowIndex <> _destino.Fila Then Return
        Using lapiz As New Pen(SystemColors.Highlight, 2)
            If _destino.Donde = 0 Then
                e.Graphics.DrawRectangle(lapiz, 1, e.RowBounds.Top + 1, grilla.ClientSize.Width - 3, e.RowBounds.Height - 3)
            Else
                Dim y = If(_destino.Donde < 0, e.RowBounds.Top + 1, e.RowBounds.Bottom - 2)
                e.Graphics.DrawLine(lapiz, 0, y, grilla.ClientSize.Width, y)
            End If
        End Using
    End Sub

    Private Sub grilla_CurrentCellDirtyStateChanged(sender As Object, e As EventArgs) Handles grilla.CurrentCellDirtyStateChanged
        ' Las casillas actuan en el clic.
        If grilla.IsCurrentCellDirty Then grilla.CommitEdit(DataGridViewDataErrorContexts.Commit)
    End Sub

    Private Sub grilla_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles grilla.CellValueChanged
        If _llenando OrElse e.RowIndex < 0 Then Return
        If e.ColumnIndex = colOculta.Index Then Oculta()
        If e.ColumnIndex = colCambia.Index OrElse e.ColumnIndex = colTapa.Index OrElse e.ColumnIndex = colOculta.Index Then Invalida()
    End Sub

    Private Sub btnCamara_Click(sender As Object, e As EventArgs) Handles btnCamara.Click
        Preview?.ResetCamera(True)
        If Preview IsNot Nothing Then Preview.UpdateRequired = True
    End Sub

    Private Sub grilla_SelectionChanged(sender As Object, e As EventArgs) Handles grilla.SelectionChanged, chkResalta.CheckedChanged
        If _llenando OrElse _sesion Is Nothing OrElse _cts IsNot Nothing OrElse _dibujando Then Return
        MuestraDetalle()
    End Sub

    ''' <summary>De la prenda elegida: como la dibuja el juego y, si se calculo, las cuentas etapa por etapa.</summary>
    Private Sub MuestraDetalle()
        If _sesion Is Nothing Then Return
        Dim elegidas = grilla.SelectedRows.Cast(Of DataGridViewRow)().ToList()
        _sesion.Resalta(If(chkResalta.Checked, elegidas.Select(Function(f) Nombre(f)).ToHashSet(StringComparer.OrdinalIgnoreCase), New HashSet(Of String)))
        If elegidas.Count <> 1 Then
            lblDetalle.Text = If(elegidas.Count = 0, "", $"{elegidas.Count} garments selected.")
            Return
        End If
        Dim texto = CStr(elegidas(0).Tag)
        Dim r As LayeringSession.ResultadoDeForma = Nothing
        If _hayResultado AndAlso _sesion.Resultados.TryGetValue(Nombre(elegidas(0)), r) Then
            texto &= vbCrLf & $"{r.TriangulosOcultos:N0} triangles nobody can see. Vertices: {r.TrasTopologia:N0} safe to remove, {r.Zap.Count:N0} after the margin; {r.Movidos.Count:N0} moved under a garment above."
            If r.Asoman > 0 Then texto &= $" {r.Asoman:N0} {If(r.Asoman = 1, "triangle still pokes", "triangles still poke")} through{If(r.SeCorto, " (it ran out of rounds)", "")}."
        End If
        lblDetalle.Text = texto
    End Sub

    ' ─── Opciones ────────────────────────────────────────────────────────────

    ''' <summary>Pone en los controles lo que dicen las opciones. Lo que un archivo de configuracion traiga fuera de lo que admite cada control queda en su borde.</summary>
    Private Sub PonOpciones(o As LayeringOptions)
        Dim a = o.Ajustes
        cboTapado.SelectedIndex = If([Enum].IsDefined(o.Tapado), CInt(o.Tapado), 0)
        chkMeter.Checked = o.Meter
        chkPesos.Checked = o.CopiarPesos
        chkEnPose.Checked = o.EnLaPose
        Pon(nudDirecciones, a.Direcciones)
        Pon(nudUmbral, a.Umbral)
        Pon(nudLuz, a.Luz)
        Pon(nudRasante, a.Rasante)
        Pon(nudHolgura, a.Holgura)
        Pon(nudOrigen, a.Sesgo)
        Pon(nudMargen, a.Margen)
        Pon(nudSeparacion, a.Separacion)
        Pon(nudExtension, a.Extension)
        Pon(nudAngulo, a.Angulo)
        Pon(nudGrosor, a.Grosor)
        chkPegadas.Checked = a.Pegadas
        Pon(nudVueltas, a.Vueltas)
        Pon(nudPasadas, a.Pasadas)
        Pon(nudAbertura, a.Abertura)
    End Sub

    Private Shared Sub Pon(control As NumericUpDown, valor As Single)
        control.Value = If(valor > CSng(control.Minimum), If(valor < CSng(control.Maximum), CDec(valor), control.Maximum), control.Minimum)
    End Sub

    Private Function LeeOpciones() As LayeringOptions
        Return New LayeringOptions With {
            .Tapado = CType(cboTapado.SelectedIndex, LayeringOptions.LoTapado),
            .Meter = chkMeter.Checked, .CopiarPesos = chkPesos.Checked, .EnLaPose = chkEnPose.Checked,
            .Ajustes = New LayeringEngine.Ajustes With {
                .Direcciones = CInt(nudDirecciones.Value), .Umbral = CSng(nudUmbral.Value), .Luz = CSng(nudLuz.Value),
                .Rasante = CSng(nudRasante.Value), .Holgura = CSng(nudHolgura.Value), .Sesgo = CSng(nudOrigen.Value),
                .Margen = CInt(nudMargen.Value), .Abertura = CSng(nudAbertura.Value),
                .Separacion = CSng(nudSeparacion.Value), .Extension = CSng(nudExtension.Value), .Angulo = CSng(nudAngulo.Value), .Grosor = CSng(nudGrosor.Value), .Pegadas = chkPegadas.Checked, .Vueltas = CInt(nudVueltas.Value), .Pasadas = CInt(nudPasadas.Value)}}
    End Function

    ''' <summary>Las opciones, a las de fabrica, tambien para la proxima vez. El orden y el papel de cada prenda, el preset, la pose y lo que se mira no son opciones: quedan.</summary>
    Private Sub btnRestaura_Click(sender As Object, e As EventArgs) Handles btnRestaura.Click
        _llenando = True
        PonOpciones(New LayeringOptions)
        _llenando = False
        WM_Config.Current.Layering = New LayeringOptions
        Invalida()
    End Sub

    Private Sub Ajuste_Changed(sender As Object, e As EventArgs) Handles nudSeparacion.ValueChanged, nudExtension.ValueChanged, nudAngulo.ValueChanged, nudGrosor.ValueChanged, chkPegadas.CheckedChanged, nudVueltas.ValueChanged, nudPasadas.ValueChanged, nudAbertura.ValueChanged, nudMargen.ValueChanged, nudUmbral.ValueChanged,
        nudLuz.ValueChanged, nudRasante.ValueChanged, nudHolgura.ValueChanged, nudOrigen.ValueChanged, chkPesos.CheckedChanged, chkMeter.CheckedChanged,
        nudDirecciones.ValueChanged, chkEnPose.CheckedChanged, cboTapado.SelectedIndexChanged
        Invalida()
    End Sub

    ''' <summary>Cambio algo desde el ultimo calculo: lo que se ve ya no es lo que se aceptaria.</summary>
    Private Sub Invalida()
        If _llenando Then Return
        If _hayResultado Then
            Estado("Something changed: press Calculate again.")
            For Each f In Filas()
                f.Cells(colResultado.Index).Value = ""
            Next
        Else
            EstadoInicial()
        End If
        _hayResultado = False
        Habilita()
    End Sub

    Private Sub Habilita()
        Dim corriendo = _cts IsNot Nothing
        Dim lista = _sesion IsNot Nothing AndAlso Not corriendo AndAlso Not _dibujando
        grilla.Enabled = lista
        pnlBotones.Enabled = lista
        tabAjustes.Enabled = lista
        cboPreset.Enabled = lista
        cboPose.Enabled = lista
        chkResalta.Enabled = lista
        optDespues.Enabled = lista AndAlso _hayResultado
        optAntes.Enabled = lista AndAlso _hayResultado
        chkPesos.Enabled = chkMeter.Checked
        btnAceptar.Enabled = lista AndAlso _hayResultado
        btnCalcular.Text = If(corriendo, "Stop", "Calculate")
        Dim p = If(lista, Papeles().Where(Function(x) Not x.Value.Oculta).ToList(), Nothing)
        btnCalcular.Enabled = corriendo OrElse (lista AndAlso (chkMeter.Checked OrElse cboTapado.SelectedIndex <> LayeringOptions.LoTapado.Dejar OrElse _sesion.HayAlgoSuyo()) AndAlso p.Any(Function(x) x.Value.Cambia) AndAlso
                                                p.Any(Function(x) x.Value.Tapa AndAlso p.Any(Function(y) y.Value.Cambia AndAlso y.Key <> x.Key)))
        barra.Visible = corriendo
    End Sub

    ' ─── Calculo ─────────────────────────────────────────────────────────────

    Private Async Sub btnCalcular_Click(sender As Object, e As EventArgs) Handles btnCalcular.Click
        If _cts IsNot Nothing Then
            _cts.Cancel()
            Return
        End If
        Dim op = LeeOpciones()
        ' Lo que se usa es lo que se encuentra la proxima vez. El archivo lo escribe la ventana principal al cerrar, con las demas opciones.
        WM_Config.Current.Layering = op
        _cts = New CancellationTokenSource()
        _hayResultado = False
        Habilita()
        Try
            Estado(If(op.Meter, "Putting each garment under the ones above it...", "Looking from every side..."))
            Dim progreso As New Progress(Of Integer)(
                Sub(p)
                    If _cts Is Nothing OrElse IsDisposed Then Return
                    barra.Value = Math.Max(barra.Value, Math.Min(100, p))
                    Estado("Looking from every side for what cannot be seen...")
                End Sub)
            Await _sesion.Calcular(op, Papeles(), progreso, _cts.Token)
            _hayResultado = True
            _llenando = True
            optDespues.Checked = True
            _llenando = False
            MuestraResumen(op)
        Catch ex As OperationCanceledException
            Estado("Stopped. The garments are as they were.")
        Catch ex As Exception
            Logger.LogLazy(Function() "[LAYERING] calculate: " & ex.ToString())
            Estado("The calculation failed: " & ex.Message, True)
        Finally
            _cts.Dispose()
            _cts = Nothing
            barra.Value = 0
        End Try
        If CierraSiPidieron() Then Return
        If Not _hayResultado Then Await Espera(Function() _sesion.Muestra(PoseElegida(), True)) Else Habilita()
        MuestraDetalle()
    End Sub

    ''' <summary>⛔ Un cero no se informa como un exito silencioso: se nombran los ajustes que suelen recortar, en orden.</summary>
    Private Sub MuestraResumen(op As LayeringOptions)
        Dim r = _sesion.Resultados
        For Each f In Filas()
            Dim x As LayeringSession.ResultadoDeForma = Nothing
            f.Cells(colResultado.Index).Value = If(Not r.TryGetValue(Nombre(f), x), "",
                If(x.Zap.Count = 0 AndAlso x.Movidos.Count = 0 AndAlso x.Asoman = 0, "nothing to do",
                   $"{x.Zap.Count:N0} hidden" & If(x.Movidos.Count > 0, $", {x.Movidos.Count:N0} moved", "") & If(x.Asoman > 0, $", {x.Asoman:N0} poke", "")))
        Next
        Dim ocultos = r.Values.Sum(Function(x) x.Zap.Count), movidos = r.Values.Sum(Function(x) x.Movidos.Count), asoman = r.Values.Sum(Function(x) x.Asoman)
        Dim avisos = String.Concat(_sesion.Avisos.Append(AvisoDePreset()).Where(Function(x) x <> "").Select(Function(x) " " & x))
        If ocultos > 0 OrElse movidos > 0 OrElse asoman > 0 Then
            Estado($"{ocultos:N0} hidden vertices" & If(op.Tapado = LayeringOptions.LoTapado.SliderZap, " removed", If(op.Tapado = LayeringOptions.LoTapado.Mascara, " marked (hold Ctrl to paint)", " found")) &
                   $", {movidos:N0} moved under the garment above." &
                   If(asoman > 0, $" {asoman:N0} {If(asoman = 1, "triangle still pokes", "triangles still poke")} through: " & If(r.Values.Any(Function(x) x.Asoman > 0 AndAlso x.SeCorto), "raise Rounds, or check them and hide them by hand.", "check them, or hide them by hand."), "") & avisos,
                   asoman > 0 OrElse avisos <> "")
            Return
        End If
        If op.Tapado = LayeringOptions.LoTapado.Dejar Then
            Estado(If(op.Meter, "Nothing pokes through: nothing had to move.", "Nothing was asked for: what this tool had done before is taken out.") & avisos, avisos <> "")
            Return
        End If
        Dim pistas As New List(Of String)
        If nudHolgura.Value > nudHolgura.Minimum Then pistas.Add("lower Clearance")
        If nudRasante.Value < nudRasante.Maximum Then pistas.Add("raise Ignore flat views")
        If op.Ajustes.Margen > 0 Then pistas.Add("lower Margin to 0")
        Estado("Nothing is hidden with these settings." & If(pistas.Count > 0, " Try: " & String.Join(", ", pistas) & ".", "") & avisos, True)
    End Sub

    ' ─── Mirar ───────────────────────────────────────────────────────────────

    Private Function PoseElegida() As Poses_class
        Dim p As Poses_class = Nothing
        If cboPose.SelectedIndex > 0 Then WM_SliderPresets.Poses.TryGetValue(CStr(cboPose.SelectedItem), p)
        Return p
    End Function

    ''' <summary>Dibuja algo de la sesion con la ventana en espera.</summary>
    Private Async Function Espera(dibujo As Func(Of Task)) As Task
        _dibujando = True
        Habilita()
        Try
            Await dibujo()
        Catch ex As Exception
            Logger.LogLazy(Function() "[LAYERING] draw: " & ex.ToString())
            Estado("The preview could not draw: " & ex.Message, True)
        Finally
            _dibujando = False
        End Try
        If Not CierraSiPidieron() Then Habilita()
    End Function

    ''' <summary>Lo que pasa al aceptar con un preset que no es el del editor; vacio si es el del editor.</summary>
    Private Function AvisoDePreset() As String
        Return If(OtroPreset Is Nothing, "", $"The result is for '{OtroPreset}': using it switches the editor to that preset, and slider values not saved there are lost.")
    End Function

    ''' <summary>Otro cuerpo: el resultado anterior no vale, y se mira el proyecto como estaba.</summary>
    Private Async Sub cboPreset_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboPreset.SelectedIndexChanged
        If _llenando OrElse _sesion Is Nothing OrElse _cts IsNot Nothing OrElse _dibujando Then Return
        Invalida()
        Dim cual As SlidersPreset_Class = _preset
        If OtroPreset IsNot Nothing Then cual = WM_SliderPresets.Presets(OtroPreset)
        Await Espera(Function() _sesion.CambiaPreset(cual, PoseElegida()))
        If OtroPreset IsNot Nothing AndAlso Not IsDisposed Then Estado(AvisoDePreset())
        MuestraDetalle()
    End Sub

    Private Async Sub cboPose_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboPose.SelectedIndexChanged
        If _llenando OrElse _sesion Is Nothing OrElse _cts IsNot Nothing OrElse _dibujando Then Return
        If chkEnPose.Checked Then Invalida()
        Await Espera(Function() _sesion.Muestra(PoseElegida()))
    End Sub

    Private Async Sub optAntes_CheckedChanged(sender As Object, e As EventArgs) Handles optAntes.CheckedChanged
        If _llenando OrElse _sesion Is Nothing OrElse _cts IsNot Nothing OrElse _dibujando OrElse Not _hayResultado Then Return
        Await Espera(Function() _sesion.MuestraResultado(Not optAntes.Checked))
        If IsDisposed OrElse Not optAntes.Checked OrElse Not _sesion.SeVeElTrabajo Then Return
        ' El antes no se pudo armar (lo dice el estado): se sigue viendo el resultado, y el boton dice eso.
        _llenando = True
        optDespues.Checked = True
        _llenando = False
    End Sub

    ' ─── Cierre ──────────────────────────────────────────────────────────────

    Private Sub btnAceptar_Click(sender As Object, e As EventArgs) Handles btnAceptar.Click
        DialogResult = DialogResult.OK
    End Sub

    Private Function CierraSiPidieron() As Boolean
        If Not _cerrarAlTerminar Then Return False
        Close()
        Return True
    End Function

    Private Sub Layering_Form_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        If _cts IsNot Nothing OrElse _dibujando Then
            ' Lo que corre usa el preview: se corta y la ventana se cierra cuando termina de soltarlo.
            _cts?.Cancel()
            _cerrarAlTerminar = True
            e.Cancel = True
            Return
        End If
        PreviewControl.Release(Preview)
    End Sub

End Class
