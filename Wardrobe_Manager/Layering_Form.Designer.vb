' Version Uploaded of Wardrobe 3.2.0
<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class Layering_Form
    Inherits FO4_Base_Library.IconFormBase

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    ' LAYOUT: la estructura del Editor (Editor_Form). A la izquierda los controles en grupos con titulo, de arriba a abajo en el orden en que se usan:
    ' las prendas con su orden y su papel, que hacer, y «Finish» con el estado y los tres botones. A la derecha «Render»: la pose, el antes / despues y
    ' el preview. Los controles de ajuste van alineados a la derecha. Los iconos, por ImageKey (IconFormBase).
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        pnlIzquierdo = New Panel()
        grpPrendas = New GroupBox()
        grilla = New DataGridView()
        colCapa = New DataGridViewTextBoxColumn()
        colForma = New DataGridViewTextBoxColumn()
        colCambia = New DataGridViewCheckBoxColumn()
        colTapa = New DataGridViewCheckBoxColumn()
        colOculta = New DataGridViewCheckBoxColumn()
        colResultado = New DataGridViewTextBoxColumn()
        pnlBotones = New Panel()
        btnAfuera = New Button()
        btnAdentro = New Button()
        btnJunta = New Button()
        btnTodas = New Button()
        btnSoloElegidas = New Button()
        lblDetalle = New Label()
        tabAjustes = New TabControl()
        tabQue = New TabPage()
        tabRayos = New TabPage()
        grpTapado = New GroupBox()
        lblTapado = New Label()
        cboTapado = New ComboBox()
        lblMargen = New Label()
        nudMargen = New NumericUpDown()
        grpAsoma = New GroupBox()
        chkMeter = New CheckBox()
        lblMeterPista = New Label()
        tabMeter = New TabPage()
        lblSeparacion = New Label()
        nudSeparacion = New NumericUpDown()
        lblSeparacionPista = New Label()
        lblExtension = New Label()
        nudExtension = New NumericUpDown()
        lblExtensionPista = New Label()
        lblAngulo = New Label()
        nudAngulo = New NumericUpDown()
        lblAnguloPista = New Label()
        lblGrosor = New Label()
        nudGrosor = New NumericUpDown()
        lblGrosorPista = New Label()
        lblVueltas = New Label()
        nudVueltas = New NumericUpDown()
        lblVueltasPista = New Label()
        lblPasadas = New Label()
        nudPasadas = New NumericUpDown()
        chkEnPose = New CheckBox()
        lblPasadasPista = New Label()
        chkPegadas = New CheckBox()
        lblPegadasPista = New Label()
        chkPesos = New CheckBox()
        lblPesosPista = New Label()
        lblCalidad = New Label()
        nudDirecciones = New NumericUpDown()
        lblCalidadPista = New Label()
        lblAbertura = New Label()
        nudAbertura = New NumericUpDown()
        lblAberturaPista = New Label()
        lblUmbral = New Label()
        nudUmbral = New NumericUpDown()
        lblUmbralPista = New Label()
        lblLuz = New Label()
        nudLuz = New NumericUpDown()
        lblLuzPista = New Label()
        lblRasante = New Label()
        nudRasante = New NumericUpDown()
        lblRasantePista = New Label()
        lblHolgura = New Label()
        nudHolgura = New NumericUpDown()
        lblHolguraPista = New Label()
        lblOrigen = New Label()
        nudOrigen = New NumericUpDown()
        lblOrigenPista = New Label()
        btnRestaura = New Button()
        grpFin = New GroupBox()
        lblEstado = New Label()
        barra = New ProgressBar()
        btnCalcular = New Button()
        btnAceptar = New Button()
        btnCancelar = New Button()
        pnlDerecho = New Panel()
        grpRender = New GroupBox()
        pnlPreview = New Panel()
        tblVista = New TableLayoutPanel()
        lblPreset = New Label()
        cboPreset = New ComboBox()
        lblPose = New Label()
        cboPose = New ComboBox()
        optAntes = New RadioButton()
        optDespues = New RadioButton()
        grpVista = New GroupBox()
        chkResalta = New CheckBox()
        btnCamara = New Button()
        pnlIzquierdo.SuspendLayout()
        grpPrendas.SuspendLayout()
        pnlBotones.SuspendLayout()
        tabAjustes.SuspendLayout()
        tabQue.SuspendLayout()
        grpTapado.SuspendLayout()
        grpAsoma.SuspendLayout()
        tabMeter.SuspendLayout()
        tabRayos.SuspendLayout()
        grpFin.SuspendLayout()
        pnlDerecho.SuspendLayout()
        grpRender.SuspendLayout()
        tblVista.SuspendLayout()
        grpVista.SuspendLayout()
        CType(grilla, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudMargen, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudDirecciones, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudSeparacion, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudExtension, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudAngulo, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudGrosor, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudVueltas, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudPasadas, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudAbertura, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudUmbral, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudLuz, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudRasante, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudHolgura, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(nudOrigen, System.ComponentModel.ISupportInitialize).BeginInit()
        SuspendLayout()
        '
        ' pnlIzquierdo
        '
        pnlIzquierdo.Controls.Add(grpPrendas)
        pnlIzquierdo.Controls.Add(tabAjustes)
        pnlIzquierdo.Controls.Add(grpFin)
        pnlIzquierdo.Name = "pnlIzquierdo"
        pnlIzquierdo.Dock = DockStyle.Left
        pnlIzquierdo.Padding = New Padding(8, 4, 4, 8)
        pnlIzquierdo.Size = New Size(560, 860)
        pnlIzquierdo.TabIndex = 0
        '
        ' grpPrendas
        '
        grpPrendas.Controls.Add(grilla)
        grpPrendas.Controls.Add(pnlBotones)
        grpPrendas.Controls.Add(lblDetalle)
        grpPrendas.Name = "grpPrendas"
        grpPrendas.Dock = DockStyle.Fill
        grpPrendas.Padding = New Padding(8, 4, 8, 6)
        grpPrendas.TabIndex = 0
        grpPrendas.TabStop = False
        grpPrendas.Text = "Garments: the outermost on top, drag them to change the order"
        '
        ' grilla
        '
        grilla.Columns.AddRange(New DataGridViewColumn() {colCapa, colForma, colCambia, colTapa, colOculta, colResultado})
        grilla.Name = "grilla"
        grilla.AllowDrop = True
        grilla.AllowUserToAddRows = False
        grilla.AllowUserToDeleteRows = False
        grilla.AllowUserToResizeRows = False
        grilla.AllowUserToResizeColumns = False
        grilla.BackgroundColor = SystemColors.Window
        grilla.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        grilla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
        grilla.Dock = DockStyle.Fill
        grilla.GridColor = SystemColors.ControlLight
        grilla.RowHeadersVisible = False
        grilla.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        grilla.TabIndex = 0
        '
        ' colCapa
        '
        colCapa.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
        colCapa.SortMode = DataGridViewColumnSortMode.NotSortable
        colCapa.Name = "colCapa"
        colCapa.HeaderText = "Layer"
        colCapa.ReadOnly = True
        colCapa.Width = 48
        '
        ' colForma
        '
        colForma.SortMode = DataGridViewColumnSortMode.NotSortable
        colForma.Name = "colForma"
        colForma.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        colForma.HeaderText = "Garment"
        colForma.ReadOnly = True
        '
        ' colCambia
        '
        colCambia.SortMode = DataGridViewColumnSortMode.NotSortable
        colCambia.Name = "colCambia"
        colCambia.HeaderText = "Change"
        colCambia.ToolTipText = "This garment is changed. Without it, it stays exactly as it is."
        colCambia.Width = 58
        '
        ' colTapa
        '
        colTapa.SortMode = DataGridViewColumnSortMode.NotSortable
        colTapa.Name = "colTapa"
        colTapa.HeaderText = "Covers"
        colTapa.ToolTipText = "This garment hides what is behind it."
        colTapa.Width = 56
        '
        ' colOculta
        '
        colOculta.SortMode = DataGridViewColumnSortMode.NotSortable
        colOculta.Name = "colOculta"
        colOculta.HeaderText = "Hide"
        colOculta.ToolTipText = "Left out: it is not shown here, it is not changed and it covers nothing. The project keeps it."
        colOculta.Width = 44
        '
        ' colResultado
        '
        colResultado.SortMode = DataGridViewColumnSortMode.NotSortable
        colResultado.Name = "colResultado"
        colResultado.HeaderText = "Result"
        colResultado.ToolTipText = "What the last calculation did to this garment: vertices nobody can see, and vertices moved under a garment above."
        colResultado.ReadOnly = True
        colResultado.Width = 164
        '
        ' pnlBotones
        '
        pnlBotones.Controls.Add(btnAfuera)
        pnlBotones.Controls.Add(btnAdentro)
        pnlBotones.Controls.Add(btnJunta)
        pnlBotones.Controls.Add(btnTodas)
        pnlBotones.Controls.Add(btnSoloElegidas)
        pnlBotones.Name = "pnlBotones"
        pnlBotones.Dock = DockStyle.Bottom
        pnlBotones.Size = New Size(532, 38)
        pnlBotones.TabIndex = 1
        '
        ' btnAfuera
        '
        btnAfuera.Name = "btnAfuera"
        btnAfuera.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnAfuera.Location = New Point(0, 7)
        btnAfuera.Size = New Size(92, 26)
        btnAfuera.TabIndex = 0
        btnAfuera.Text = "▲ Outward"
        btnAfuera.UseVisualStyleBackColor = True
        '
        ' btnAdentro
        '
        btnAdentro.Name = "btnAdentro"
        btnAdentro.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnAdentro.Location = New Point(98, 7)
        btnAdentro.Size = New Size(92, 26)
        btnAdentro.TabIndex = 1
        btnAdentro.Text = "▼ Inward"
        btnAdentro.UseVisualStyleBackColor = True
        '
        ' btnJunta
        '
        btnJunta.Name = "btnJunta"
        btnJunta.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnJunta.Location = New Point(196, 7)
        btnJunta.Size = New Size(92, 26)
        btnJunta.TabIndex = 2
        btnJunta.Text = "Same layer"
        btnJunta.UseVisualStyleBackColor = True
        '
        ' btnTodas
        '
        btnTodas.Name = "btnTodas"
        btnTodas.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnTodas.Location = New Point(322, 7)
        btnTodas.Size = New Size(92, 26)
        btnTodas.TabIndex = 3
        btnTodas.Text = "Change all"
        btnTodas.UseVisualStyleBackColor = True
        '
        ' btnSoloElegidas
        '
        btnSoloElegidas.Name = "btnSoloElegidas"
        btnSoloElegidas.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnSoloElegidas.Location = New Point(420, 7)
        btnSoloElegidas.Size = New Size(112, 26)
        btnSoloElegidas.TabIndex = 4
        btnSoloElegidas.Text = "Only selected"
        btnSoloElegidas.UseVisualStyleBackColor = True
        '
        ' lblDetalle
        '
        lblDetalle.Name = "lblDetalle"
        lblDetalle.Dock = DockStyle.Bottom
        lblDetalle.ForeColor = SystemColors.GrayText
        lblDetalle.Size = New Size(532, 36)
        lblDetalle.TabIndex = 2
        '
        ' tabAjustes
        '
        tabAjustes.Controls.Add(tabQue)
        tabAjustes.Controls.Add(tabMeter)
        tabAjustes.Controls.Add(tabRayos)
        tabAjustes.Name = "tabAjustes"
        tabAjustes.Dock = DockStyle.Bottom
        tabAjustes.ImageList = IconsSmall
        tabAjustes.Size = New Size(548, 270)
        tabAjustes.TabIndex = 1
        '
        ' tabQue
        '
        tabQue.Controls.Add(grpTapado)
        tabQue.Controls.Add(grpAsoma)
        tabQue.Controls.Add(chkEnPose)
        tabQue.Controls.Add(btnRestaura)
        tabQue.Name = "tabQue"
        tabQue.BackColor = SystemColors.Control
        tabQue.ImageKey = "Configure"
        tabQue.Padding = New Padding(3)
        tabQue.TabIndex = 0
        tabQue.Text = "What to do"
        '
        ' tabRayos
        '
        tabRayos.Controls.Add(lblCalidad)
        tabRayos.Controls.Add(nudDirecciones)
        tabRayos.Controls.Add(lblCalidadPista)
        tabRayos.Controls.Add(lblAbertura)
        tabRayos.Controls.Add(nudAbertura)
        tabRayos.Controls.Add(lblAberturaPista)
        tabRayos.Controls.Add(lblUmbral)
        tabRayos.Controls.Add(nudUmbral)
        tabRayos.Controls.Add(lblUmbralPista)
        tabRayos.Controls.Add(lblLuz)
        tabRayos.Controls.Add(nudLuz)
        tabRayos.Controls.Add(lblLuzPista)
        tabRayos.Controls.Add(lblRasante)
        tabRayos.Controls.Add(nudRasante)
        tabRayos.Controls.Add(lblRasantePista)
        tabRayos.Controls.Add(lblHolgura)
        tabRayos.Controls.Add(nudHolgura)
        tabRayos.Controls.Add(lblHolguraPista)
        tabRayos.Controls.Add(lblOrigen)
        tabRayos.Controls.Add(nudOrigen)
        tabRayos.Controls.Add(lblOrigenPista)
        tabRayos.Name = "tabRayos"
        tabRayos.AutoScroll = True
        tabRayos.BackColor = SystemColors.Control
        tabRayos.ImageKey = "Filter"
        tabRayos.Padding = New Padding(3)
        tabRayos.TabIndex = 2
        tabRayos.Text = "Finding hidden parts"
        '
        ' tabMeter
        '
        tabMeter.Controls.Add(lblSeparacion)
        tabMeter.Controls.Add(nudSeparacion)
        tabMeter.Controls.Add(lblSeparacionPista)
        tabMeter.Controls.Add(lblExtension)
        tabMeter.Controls.Add(nudExtension)
        tabMeter.Controls.Add(lblExtensionPista)
        tabMeter.Controls.Add(lblAngulo)
        tabMeter.Controls.Add(nudAngulo)
        tabMeter.Controls.Add(lblAnguloPista)
        tabMeter.Controls.Add(lblGrosor)
        tabMeter.Controls.Add(nudGrosor)
        tabMeter.Controls.Add(lblGrosorPista)
        tabMeter.Controls.Add(lblVueltas)
        tabMeter.Controls.Add(nudVueltas)
        tabMeter.Controls.Add(lblVueltasPista)
        tabMeter.Controls.Add(lblPasadas)
        tabMeter.Controls.Add(nudPasadas)
        tabMeter.Controls.Add(lblPasadasPista)
        tabMeter.Controls.Add(chkPegadas)
        tabMeter.Controls.Add(lblPegadasPista)
        tabMeter.Name = "tabMeter"
        tabMeter.AutoScroll = True
        tabMeter.BackColor = SystemColors.Control
        tabMeter.ImageKey = "Filter"
        tabMeter.Padding = New Padding(3)
        tabMeter.TabIndex = 1
        tabMeter.Text = "Moving under"
        '
        ' lblSeparacion
        '
        lblSeparacion.Name = "lblSeparacion"
        lblSeparacion.AutoSize = True
        lblSeparacion.Location = New Point(10, 11)
        lblSeparacion.TabIndex = 0
        lblSeparacion.Text = "Distance under the garment above"
        '
        ' nudSeparacion
        '
        nudSeparacion.Name = "nudSeparacion"
        nudSeparacion.DecimalPlaces = 2
        nudSeparacion.Increment = New Decimal(New Integer() {5, 0, 0, 131072})
        nudSeparacion.Location = New Point(442, 8)
        nudSeparacion.Maximum = New Decimal(New Integer() {500, 0, 0, 131072})
        nudSeparacion.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        nudSeparacion.Size = New Size(70, 23)
        nudSeparacion.TabIndex = 1
        nudSeparacion.TextAlign = HorizontalAlignment.Right
        nudSeparacion.Value = New Decimal(New Integer() {10, 0, 0, 131072})
        '
        ' lblSeparacionPista
        '
        lblSeparacionPista.Name = "lblSeparacionPista"
        lblSeparacionPista.ForeColor = SystemColors.GrayText
        lblSeparacionPista.Location = New Point(10, 29)
        lblSeparacionPista.Size = New Size(428, 17)
        lblSeparacionPista.TabIndex = 2
        lblSeparacionPista.Text = "How far below it what was moved ends up."
        '
        ' lblExtension
        '
        lblExtension.Name = "lblExtension"
        lblExtension.AutoSize = True
        lblExtension.Location = New Point(10, 57)
        lblExtension.TabIndex = 3
        lblExtension.Text = "Length over which it narrows"
        '
        ' nudExtension
        '
        nudExtension.Name = "nudExtension"
        nudExtension.DecimalPlaces = 2
        nudExtension.Increment = New Decimal(New Integer() {50, 0, 0, 131072})
        nudExtension.Location = New Point(442, 54)
        nudExtension.Maximum = New Decimal(New Integer() {5000, 0, 0, 131072})
        nudExtension.Minimum = New Decimal(New Integer() {50, 0, 0, 131072})
        nudExtension.Size = New Size(70, 23)
        nudExtension.TabIndex = 4
        nudExtension.TextAlign = HorizontalAlignment.Right
        nudExtension.Value = New Decimal(New Integer() {400, 0, 0, 131072})
        '
        ' lblExtensionPista
        '
        lblExtensionPista.Name = "lblExtensionPista"
        lblExtensionPista.ForeColor = SystemColors.GrayText
        lblExtensionPista.Location = New Point(10, 75)
        lblExtensionPista.Size = New Size(428, 17)
        lblExtensionPista.TabIndex = 5
        lblExtensionPista.Text = "Longer: the cloth narrows more gently, from further away."
        '
        ' lblAngulo
        '
        lblAngulo.Name = "lblAngulo"
        lblAngulo.AutoSize = True
        lblAngulo.Location = New Point(10, 103)
        lblAngulo.TabIndex = 6
        lblAngulo.Text = "How far to the side it still counts as in front (degrees)"
        '
        ' nudAngulo
        '
        nudAngulo.Name = "nudAngulo"
        nudAngulo.DecimalPlaces = 0
        nudAngulo.Increment = New Decimal(New Integer() {5, 0, 0, 0})
        nudAngulo.Location = New Point(442, 100)
        nudAngulo.Maximum = New Decimal(New Integer() {90, 0, 0, 0})
        nudAngulo.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        nudAngulo.Size = New Size(70, 23)
        nudAngulo.TabIndex = 7
        nudAngulo.TextAlign = HorizontalAlignment.Right
        nudAngulo.Value = New Decimal(New Integer() {45, 0, 0, 0})
        '
        ' lblAnguloPista
        '
        lblAnguloPista.Name = "lblAnguloPista"
        lblAnguloPista.ForeColor = SystemColors.GrayText
        lblAnguloPista.Location = New Point(10, 121)
        lblAnguloPista.Size = New Size(428, 17)
        lblAnguloPista.TabIndex = 8
        lblAnguloPista.Text = "Higher: it also pushes what only passes through, and deforms it."
        '
        ' lblGrosor
        '
        lblGrosor.Name = "lblGrosor"
        lblGrosor.AutoSize = True
        lblGrosor.Location = New Point(10, 149)
        lblGrosor.TabIndex = 9
        lblGrosor.Text = "Thickness of lined cloth"
        '
        ' nudGrosor
        '
        nudGrosor.Name = "nudGrosor"
        nudGrosor.DecimalPlaces = 2
        nudGrosor.Increment = New Decimal(New Integer() {10, 0, 0, 131072})
        nudGrosor.Location = New Point(442, 146)
        nudGrosor.Maximum = New Decimal(New Integer() {1000, 0, 0, 131072})
        nudGrosor.Minimum = New Decimal(New Integer() {0, 0, 0, 131072})
        nudGrosor.Size = New Size(70, 23)
        nudGrosor.TabIndex = 10
        nudGrosor.TextAlign = HorizontalAlignment.Right
        nudGrosor.Value = New Decimal(New Integer() {100, 0, 0, 131072})
        '
        ' lblGrosorPista
        '
        lblGrosorPista.Name = "lblGrosorPista"
        lblGrosorPista.ForeColor = SystemColors.GrayText
        lblGrosorPista.Location = New Point(10, 165)
        lblGrosorPista.Size = New Size(428, 30)
        lblGrosorPista.TabIndex = 11
        lblGrosorPista.Text = "Double cloth up to this thick is taken as one piece. Raise it if thicker cloth, like a turned-back cuff, stays outside. 0 = no linings."
        '
        ' lblVueltas
        '
        lblVueltas.Name = "lblVueltas"
        lblVueltas.AutoSize = True
        lblVueltas.Location = New Point(10, 209)
        lblVueltas.TabIndex = 12
        lblVueltas.Text = "Rounds"
        '
        ' nudVueltas
        '
        nudVueltas.Name = "nudVueltas"
        nudVueltas.DecimalPlaces = 0
        nudVueltas.Increment = New Decimal(New Integer() {1, 0, 0, 0})
        nudVueltas.Location = New Point(442, 206)
        nudVueltas.Maximum = New Decimal(New Integer() {200, 0, 0, 0})
        nudVueltas.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        nudVueltas.Size = New Size(70, 23)
        nudVueltas.TabIndex = 13
        nudVueltas.TextAlign = HorizontalAlignment.Right
        nudVueltas.Value = New Decimal(New Integer() {30, 0, 0, 0})
        '
        ' lblVueltasPista
        '
        lblVueltasPista.Name = "lblVueltasPista"
        lblVueltasPista.ForeColor = SystemColors.GrayText
        lblVueltasPista.Location = New Point(10, 227)
        lblVueltasPista.Size = New Size(428, 17)
        lblVueltasPista.TabIndex = 14
        lblVueltasPista.Text = "Move, look again, move again. It ends sooner when nothing pokes through."
        '
        ' lblPasadas
        '
        lblPasadas.Name = "lblPasadas"
        lblPasadas.AutoSize = True
        lblPasadas.Location = New Point(10, 255)
        lblPasadas.TabIndex = 15
        lblPasadas.Text = "Passes per round"
        '
        ' nudPasadas
        '
        nudPasadas.Name = "nudPasadas"
        nudPasadas.DecimalPlaces = 0
        nudPasadas.Increment = New Decimal(New Integer() {10, 0, 0, 0})
        nudPasadas.Location = New Point(442, 252)
        nudPasadas.Maximum = New Decimal(New Integer() {2000, 0, 0, 0})
        nudPasadas.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        nudPasadas.Size = New Size(70, 23)
        nudPasadas.TabIndex = 16
        nudPasadas.TextAlign = HorizontalAlignment.Right
        nudPasadas.Value = New Decimal(New Integer() {200, 0, 0, 0})
        '
        ' lblPasadasPista
        '
        lblPasadasPista.Name = "lblPasadasPista"
        lblPasadasPista.ForeColor = SystemColors.GrayText
        lblPasadasPista.Location = New Point(10, 273)
        lblPasadasPista.Size = New Size(428, 17)
        lblPasadasPista.TabIndex = 17
        lblPasadasPista.Text = "To make every request and the shape of the cloth agree."
        '
        ' chkPegadas
        '
        chkPegadas.Name = "chkPegadas"
        chkPegadas.AutoSize = True
        chkPegadas.Location = New Point(13, 300)
        chkPegadas.TabIndex = 18
        chkPegadas.Text = "Loose pieces follow the nearest cloth of their layer"
        chkPegadas.UseVisualStyleBackColor = True
        '
        ' lblPegadasPista
        '
        lblPegadasPista.Name = "lblPegadasPista"
        lblPegadasPista.ForeColor = SystemColors.GrayText
        lblPegadasPista.Location = New Point(10, 320)
        lblPegadasPista.Size = New Size(428, 17)
        lblPegadasPista.TabIndex = 19
        lblPegadasPista.Text = "Pieces that are not sewn to it; the farther, the less. Turn it on if one comes off."
        '
        '
        '
        '
        '
        '
        '
        ' grpTapado
        '
        grpTapado.Controls.Add(lblTapado)
        grpTapado.Controls.Add(cboTapado)
        grpTapado.Controls.Add(lblMargen)
        grpTapado.Controls.Add(nudMargen)
        grpTapado.Name = "grpTapado"
        grpTapado.Location = New Point(6, 4)
        grpTapado.Size = New Size(528, 88)
        grpTapado.TabIndex = 0
        grpTapado.TabStop = False
        grpTapado.Text = "Hidden parts"
        '
        ' lblTapado
        '
        lblTapado.Name = "lblTapado"
        lblTapado.AutoSize = True
        lblTapado.Location = New Point(8, 25)
        lblTapado.TabIndex = 0
        lblTapado.Text = "What to do with them"
        '
        ' cboTapado
        '
        cboTapado.Name = "cboTapado"
        cboTapado.DropDownStyle = ComboBoxStyle.DropDownList
        cboTapado.Location = New Point(266, 22)
        cboTapado.Size = New Size(250, 23)
        cboTapado.TabIndex = 1
        '
        ' lblMargen
        '
        lblMargen.Name = "lblMargen"
        lblMargen.AutoSize = True
        lblMargen.Location = New Point(8, 57)
        lblMargen.TabIndex = 2
        lblMargen.Text = "Margin: rows of hidden triangles to keep"
        '
        ' nudMargen
        '
        nudMargen.Name = "nudMargen"
        nudMargen.DecimalPlaces = 0
        nudMargen.Increment = New Decimal(New Integer() {1, 0, 0, 0})
        nudMargen.Location = New Point(446, 54)
        nudMargen.Maximum = New Decimal(New Integer() {10, 0, 0, 0})
        nudMargen.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
        nudMargen.Size = New Size(70, 23)
        nudMargen.TabIndex = 3
        nudMargen.TextAlign = HorizontalAlignment.Right
        nudMargen.Value = New Decimal(New Integer() {1, 0, 0, 0})
        '
        ' grpAsoma
        '
        grpAsoma.Controls.Add(chkMeter)
        grpAsoma.Controls.Add(lblMeterPista)
        grpAsoma.Controls.Add(chkPesos)
        grpAsoma.Controls.Add(lblPesosPista)
        grpAsoma.Name = "grpAsoma"
        grpAsoma.Location = New Point(6, 96)
        grpAsoma.Size = New Size(528, 100)
        grpAsoma.TabIndex = 1
        grpAsoma.TabStop = False
        grpAsoma.Text = "Clipping"
        '
        ' chkMeter
        '
        chkMeter.Name = "chkMeter"
        chkMeter.AutoSize = True
        chkMeter.Location = New Point(10, 20)
        chkMeter.TabIndex = 0
        chkMeter.Text = "Move what pokes through a garment above under it"
        chkMeter.UseVisualStyleBackColor = True
        chkMeter.Checked = True
        chkMeter.CheckState = CheckState.Checked
        '
        ' lblMeterPista
        '
        lblMeterPista.Name = "lblMeterPista"
        lblMeterPista.ForeColor = SystemColors.GrayText
        lblMeterPista.Location = New Point(28, 38)
        lblMeterPista.Size = New Size(488, 17)
        lblMeterPista.TabIndex = 1
        lblMeterPista.Text = "Only the lower garment moves, and it narrows little by little near the edge."
        '
        ' chkPesos
        '
        chkPesos.Name = "chkPesos"
        chkPesos.AutoSize = True
        chkPesos.Location = New Point(28, 58)
        chkPesos.TabIndex = 2
        chkPesos.Text = "Give it the bone weights of that garment, so both move together"
        chkPesos.UseVisualStyleBackColor = True
        chkPesos.Checked = True
        chkPesos.CheckState = CheckState.Checked
        '
        ' lblPesosPista
        '
        lblPesosPista.Name = "lblPesosPista"
        lblPesosPista.ForeColor = SystemColors.GrayText
        lblPesosPista.Location = New Point(44, 77)
        lblPesosPista.Size = New Size(472, 17)
        lblPesosPista.TabIndex = 3
        lblPesosPista.Text = "They belong to the mesh: once saved, the slider does not bring them back."
        '
        ' lblCalidad
        '
        lblCalidad.Name = "lblCalidad"
        lblCalidad.AutoSize = True
        lblCalidad.Location = New Point(10, 11)
        lblCalidad.TabIndex = 0
        lblCalidad.Text = "Directions to look from"
        '
        ' nudDirecciones
        '
        nudDirecciones.Name = "nudDirecciones"
        nudDirecciones.DecimalPlaces = 0
        nudDirecciones.Increment = New Decimal(New Integer() {128, 0, 0, 0})
        nudDirecciones.Location = New Point(442, 8)
        nudDirecciones.Maximum = New Decimal(New Integer() {16384, 0, 0, 0})
        nudDirecciones.Minimum = New Decimal(New Integer() {16, 0, 0, 0})
        nudDirecciones.Size = New Size(70, 23)
        nudDirecciones.TabIndex = 1
        nudDirecciones.TextAlign = HorizontalAlignment.Right
        nudDirecciones.Value = New Decimal(New Integer() {1024, 0, 0, 0})
        '
        ' lblCalidadPista
        '
        lblCalidadPista.Name = "lblCalidadPista"
        lblCalidadPista.ForeColor = SystemColors.GrayText
        lblCalidadPista.Location = New Point(10, 29)
        lblCalidadPista.Size = New Size(428, 17)
        lblCalidadPista.TabIndex = 2
        lblCalidadPista.Text = "More directions find narrower gaps and take longer."
        '
        ' lblAbertura
        '
        lblAbertura.Name = "lblAbertura"
        lblAbertura.AutoSize = True
        lblAbertura.Location = New Point(10, 57)
        lblAbertura.TabIndex = 3
        lblAbertura.Text = "Smallest opening to look for"
        '
        ' nudAbertura
        '
        nudAbertura.Name = "nudAbertura"
        nudAbertura.DecimalPlaces = 2
        nudAbertura.Increment = New Decimal(New Integer() {5, 0, 0, 131072})
        nudAbertura.Location = New Point(442, 54)
        nudAbertura.Maximum = New Decimal(New Integer() {1000, 0, 0, 131072})
        nudAbertura.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        nudAbertura.Size = New Size(70, 23)
        nudAbertura.TabIndex = 4
        nudAbertura.TextAlign = HorizontalAlignment.Right
        nudAbertura.Value = New Decimal(New Integer() {10, 0, 0, 131072})
        '
        ' lblAberturaPista
        '
        lblAberturaPista.Name = "lblAberturaPista"
        lblAberturaPista.ForeColor = SystemColors.GrayText
        lblAberturaPista.Location = New Point(10, 75)
        lblAberturaPista.Size = New Size(428, 17)
        lblAberturaPista.TabIndex = 5
        lblAberturaPista.Text = "What shows through a neckline, lacing or lace. Smaller sees more, slower."
        '
        ' lblUmbral
        '
        lblUmbral.Name = "lblUmbral"
        lblUmbral.AutoSize = True
        lblUmbral.Location = New Point(10, 103)
        lblUmbral.TabIndex = 6
        lblUmbral.Text = "Views that must be covered"
        '
        ' nudUmbral
        '
        nudUmbral.Name = "nudUmbral"
        nudUmbral.DecimalPlaces = 2
        nudUmbral.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        nudUmbral.Location = New Point(442, 100)
        nudUmbral.Maximum = New Decimal(New Integer() {100, 0, 0, 131072})
        nudUmbral.Minimum = New Decimal(New Integer() {50, 0, 0, 131072})
        nudUmbral.Size = New Size(70, 23)
        nudUmbral.TabIndex = 7
        nudUmbral.TextAlign = HorizontalAlignment.Right
        nudUmbral.Value = New Decimal(New Integer() {100, 0, 0, 131072})
        '
        ' lblUmbralPista
        '
        lblUmbralPista.Name = "lblUmbralPista"
        lblUmbralPista.ForeColor = SystemColors.GrayText
        lblUmbralPista.Location = New Point(10, 121)
        lblUmbralPista.Size = New Size(428, 17)
        lblUmbralPista.TabIndex = 8
        lblUmbralPista.Text = "1.00 = all of them. Lower it to hide more, at the risk of a visible hole."
        '
        ' lblLuz
        '
        lblLuz.Name = "lblLuz"
        lblLuz.AutoSize = True
        lblLuz.Location = New Point(10, 149)
        lblLuz.TabIndex = 9
        lblLuz.Text = "Light let through"
        '
        ' nudLuz
        '
        nudLuz.Name = "nudLuz"
        nudLuz.DecimalPlaces = 2
        nudLuz.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        nudLuz.Location = New Point(442, 146)
        nudLuz.Maximum = New Decimal(New Integer() {100, 0, 0, 131072})
        nudLuz.Minimum = New Decimal(New Integer() {0, 0, 0, 131072})
        nudLuz.Size = New Size(70, 23)
        nudLuz.TabIndex = 10
        nudLuz.TextAlign = HorizontalAlignment.Right
        nudLuz.Value = New Decimal(New Integer() {15, 0, 0, 131072})
        '
        ' lblLuzPista
        '
        lblLuzPista.Name = "lblLuzPista"
        lblLuzPista.ForeColor = SystemColors.GrayText
        lblLuzPista.Location = New Point(10, 167)
        lblLuzPista.Size = New Size(428, 17)
        lblLuzPista.TabIndex = 11
        lblLuzPista.Text = "See-through cloth covers when this much light or less gets through."
        '
        ' lblRasante
        '
        lblRasante.Name = "lblRasante"
        lblRasante.AutoSize = True
        lblRasante.Location = New Point(10, 195)
        lblRasante.TabIndex = 12
        lblRasante.Text = "Ignore flat views (degrees)"
        '
        ' nudRasante
        '
        nudRasante.Name = "nudRasante"
        nudRasante.DecimalPlaces = 0
        nudRasante.Increment = New Decimal(New Integer() {1, 0, 0, 0})
        nudRasante.Location = New Point(442, 192)
        nudRasante.Maximum = New Decimal(New Integer() {60, 0, 0, 0})
        nudRasante.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
        nudRasante.Size = New Size(70, 23)
        nudRasante.TabIndex = 13
        nudRasante.TextAlign = HorizontalAlignment.Right
        nudRasante.Value = New Decimal(New Integer() {0, 0, 0, 0})
        '
        ' lblRasantePista
        '
        lblRasantePista.Name = "lblRasantePista"
        lblRasantePista.ForeColor = SystemColors.GrayText
        lblRasantePista.Location = New Point(10, 213)
        lblRasantePista.Size = New Size(428, 17)
        lblRasantePista.TabIndex = 14
        lblRasantePista.Text = "A triangle seen flatter than this counts as hidden: a gap can show."
        '
        ' lblHolgura
        '
        lblHolgura.Name = "lblHolgura"
        lblHolgura.AutoSize = True
        lblHolgura.Location = New Point(10, 241)
        lblHolgura.TabIndex = 15
        lblHolgura.Text = "Clearance"
        '
        ' nudHolgura
        '
        nudHolgura.Name = "nudHolgura"
        nudHolgura.DecimalPlaces = 2
        nudHolgura.Increment = New Decimal(New Integer() {5, 0, 0, 131072})
        nudHolgura.Location = New Point(442, 238)
        nudHolgura.Maximum = New Decimal(New Integer() {500, 0, 0, 131072})
        nudHolgura.Minimum = New Decimal(New Integer() {0, 0, 0, 131072})
        nudHolgura.Size = New Size(70, 23)
        nudHolgura.TabIndex = 16
        nudHolgura.TextAlign = HorizontalAlignment.Right
        nudHolgura.Value = New Decimal(New Integer() {0, 0, 0, 131072})
        '
        ' lblHolguraPista
        '
        lblHolguraPista.Name = "lblHolguraPista"
        lblHolguraPista.ForeColor = SystemColors.GrayText
        lblHolguraPista.Location = New Point(10, 259)
        lblHolguraPista.Size = New Size(428, 17)
        lblHolguraPista.TabIndex = 17
        lblHolguraPista.Text = "What covers must be at least this far away. Tight clothes need 0."
        '
        ' lblOrigen
        '
        lblOrigen.Name = "lblOrigen"
        lblOrigen.AutoSize = True
        lblOrigen.Location = New Point(10, 287)
        lblOrigen.TabIndex = 18
        lblOrigen.Text = "Covering offset"
        '
        ' nudOrigen
        '
        nudOrigen.Name = "nudOrigen"
        nudOrigen.DecimalPlaces = 2
        nudOrigen.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        nudOrigen.Location = New Point(442, 284)
        nudOrigen.Maximum = New Decimal(New Integer() {100, 0, 0, 131072})
        nudOrigen.Minimum = New Decimal(New Integer() {0, 0, 0, 131072})
        nudOrigen.Size = New Size(70, 23)
        nudOrigen.TabIndex = 19
        nudOrigen.TextAlign = HorizontalAlignment.Right
        nudOrigen.Value = New Decimal(New Integer() {1, 0, 0, 131072})
        '
        ' lblOrigenPista
        '
        lblOrigenPista.Name = "lblOrigenPista"
        lblOrigenPista.ForeColor = SystemColors.GrayText
        lblOrigenPista.Location = New Point(10, 305)
        lblOrigenPista.Size = New Size(428, 17)
        lblOrigenPista.TabIndex = 20
        lblOrigenPista.Text = "What covers must be at least this much in front. Keep it tiny."
        '
        ' chkEnPose
        '
        chkEnPose.Name = "chkEnPose"
        chkEnPose.AutoSize = True
        chkEnPose.Location = New Point(16, 208)
        chkEnPose.TabIndex = 3
        chkEnPose.Text = "Calculate in the pose being viewed, not at rest"
        chkEnPose.UseVisualStyleBackColor = True
        '
        ' btnRestaura
        '
        btnRestaura.Name = "btnRestaura"
        btnRestaura.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnRestaura.Location = New Point(404, 204)
        btnRestaura.Size = New Size(130, 26)
        btnRestaura.TabIndex = 2
        btnRestaura.Text = "Reset to defaults"
        btnRestaura.UseVisualStyleBackColor = True
        '
        ' grpFin
        '
        grpFin.Controls.Add(lblEstado)
        grpFin.Controls.Add(barra)
        grpFin.Controls.Add(btnCalcular)
        grpFin.Controls.Add(btnAceptar)
        grpFin.Controls.Add(btnCancelar)
        grpFin.Name = "grpFin"
        grpFin.Dock = DockStyle.Bottom
        grpFin.Size = New Size(548, 118)
        grpFin.TabIndex = 2
        grpFin.TabStop = False
        grpFin.Text = "Finish"
        '
        ' lblEstado
        '
        lblEstado.Name = "lblEstado"
        lblEstado.Location = New Point(8, 20)
        lblEstado.AutoEllipsis = True
        lblEstado.Size = New Size(532, 36)
        lblEstado.TabIndex = 0
        lblEstado.Text = "Opening..."
        '
        ' barra
        '
        barra.Name = "barra"
        barra.Location = New Point(8, 58)
        barra.Size = New Size(532, 8)
        barra.TabIndex = 1
        barra.Visible = False
        '
        ' btnCalcular
        '
        btnCalcular.Name = "btnCalcular"
        btnCalcular.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnCalcular.Location = New Point(8, 74)
        btnCalcular.Size = New Size(173, 32)
        btnCalcular.TabIndex = 2
        btnCalcular.Text = "Calculate"
        btnCalcular.ImageKey = "RunProg"
        btnCalcular.ImageList = IconsSmall
        btnCalcular.TextImageRelation = TextImageRelation.ImageBeforeText
        btnCalcular.UseVisualStyleBackColor = True
        btnCalcular.Enabled = False
        '
        ' btnAceptar
        '
        btnAceptar.Name = "btnAceptar"
        btnAceptar.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnAceptar.Location = New Point(187, 74)
        btnAceptar.Size = New Size(173, 32)
        btnAceptar.TabIndex = 3
        btnAceptar.Text = "Use in the editor"
        btnAceptar.ImageKey = "FileSave"
        btnAceptar.ImageList = IconsSmall
        btnAceptar.TextImageRelation = TextImageRelation.ImageBeforeText
        btnAceptar.UseVisualStyleBackColor = True
        btnAceptar.Enabled = False
        '
        ' btnCancelar
        '
        btnCancelar.Name = "btnCancelar"
        btnCancelar.Font = New Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        btnCancelar.Location = New Point(366, 74)
        btnCancelar.Size = New Size(173, 32)
        btnCancelar.TabIndex = 4
        btnCancelar.Text = "Cancel"
        btnCancelar.ImageKey = "Cancel"
        btnCancelar.ImageList = IconsSmall
        btnCancelar.TextImageRelation = TextImageRelation.ImageBeforeText
        btnCancelar.UseVisualStyleBackColor = True
        btnCancelar.DialogResult = DialogResult.Cancel
        '
        ' pnlDerecho
        '
        pnlDerecho.Controls.Add(grpRender)
        pnlDerecho.Controls.Add(grpVista)
        pnlDerecho.Name = "pnlDerecho"
        pnlDerecho.Dock = DockStyle.Fill
        pnlDerecho.Padding = New Padding(4, 4, 8, 8)
        pnlDerecho.TabIndex = 1
        '
        ' grpRender
        '
        grpRender.Controls.Add(pnlPreview)
        grpRender.Controls.Add(tblVista)
        grpRender.Name = "grpRender"
        grpRender.Dock = DockStyle.Fill
        grpRender.Padding = New Padding(6, 4, 6, 6)
        grpRender.TabIndex = 0
        grpRender.TabStop = False
        grpRender.Text = "Render"
        '
        ' pnlPreview
        '
        pnlPreview.Name = "pnlPreview"
        pnlPreview.Dock = DockStyle.Fill
        pnlPreview.TabIndex = 1
        '
        ' tblVista
        '
        tblVista.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 70.0F))
        tblVista.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        tblVista.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 90.0F))
        tblVista.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 90.0F))
        tblVista.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
        tblVista.RowStyles.Add(New RowStyle(SizeType.Percent, 50.0F))
        tblVista.Controls.Add(lblPreset, 0, 0)
        tblVista.Controls.Add(cboPreset, 1, 0)
        tblVista.Controls.Add(lblPose, 0, 1)
        tblVista.Controls.Add(cboPose, 1, 1)
        tblVista.Controls.Add(optAntes, 2, 1)
        tblVista.Controls.Add(optDespues, 3, 1)
        tblVista.SetColumnSpan(cboPreset, 3)
        tblVista.Name = "tblVista"
        tblVista.ColumnCount = 4
        tblVista.Dock = DockStyle.Top
        tblVista.RowCount = 2
        tblVista.Size = New Size(780, 74)
        tblVista.TabIndex = 0
        '
        ' lblPreset
        '
        lblPreset.Name = "lblPreset"
        lblPreset.Dock = DockStyle.Fill
        lblPreset.Font = New Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblPreset.TabIndex = 0
        lblPreset.Text = "Preset"
        lblPreset.TextAlign = ContentAlignment.MiddleLeft
        '
        ' cboPreset
        '
        cboPreset.Name = "cboPreset"
        cboPreset.Dock = DockStyle.Fill
        cboPreset.DropDownStyle = ComboBoxStyle.DropDownList
        cboPreset.Font = New Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        cboPreset.TabIndex = 1
        '
        ' lblPose
        '
        lblPose.Name = "lblPose"
        lblPose.Dock = DockStyle.Fill
        lblPose.Font = New Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        lblPose.TabIndex = 2
        lblPose.Text = "Pose"
        lblPose.TextAlign = ContentAlignment.MiddleLeft
        '
        ' cboPose
        '
        cboPose.Name = "cboPose"
        cboPose.Dock = DockStyle.Fill
        cboPose.DropDownStyle = ComboBoxStyle.DropDownList
        cboPose.Font = New Font("Segoe UI", 11.25F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        cboPose.TabIndex = 3
        '
        ' optAntes
        '
        optAntes.Name = "optAntes"
        optAntes.Appearance = Appearance.Button
        optAntes.Dock = DockStyle.Fill
        optAntes.Enabled = False
        optAntes.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        optAntes.TabIndex = 4
        optAntes.Text = "Before"
        optAntes.TextAlign = ContentAlignment.MiddleCenter
        optAntes.UseVisualStyleBackColor = True
        '
        ' optDespues
        '
        optDespues.Name = "optDespues"
        optDespues.Appearance = Appearance.Button
        optDespues.Checked = True
        optDespues.Dock = DockStyle.Fill
        optDespues.Enabled = False
        optDespues.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        optDespues.TabIndex = 5
        optDespues.TabStop = True
        optDespues.Text = "After"
        optDespues.TextAlign = ContentAlignment.MiddleCenter
        optDespues.UseVisualStyleBackColor = True
        '
        ' grpVista
        '
        grpVista.Controls.Add(chkResalta)
        grpVista.Controls.Add(btnCamara)
        grpVista.Name = "grpVista"
        grpVista.Dock = DockStyle.Bottom
        grpVista.Size = New Size(780, 50)
        grpVista.TabIndex = 1
        grpVista.TabStop = False
        grpVista.Text = "View"
        '
        ' chkResalta
        '
        chkResalta.Name = "chkResalta"
        chkResalta.AutoSize = True
        chkResalta.Location = New Point(10, 21)
        chkResalta.TabIndex = 0
        chkResalta.Text = "Show the wireframe of the selected garments"
        chkResalta.UseVisualStyleBackColor = True
        '
        ' btnCamara
        '
        btnCamara.Name = "btnCamara"
        btnCamara.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        btnCamara.Location = New Point(620, 17)
        btnCamara.Size = New Size(150, 26)
        btnCamara.TabIndex = 1
        btnCamara.Text = "Reset camera"
        btnCamara.UseVisualStyleBackColor = True
        '
        ' Layering_Form
        '
        AutoScaleDimensions = New SizeF(7.0F, 15.0F)
        AutoScaleMode = AutoScaleMode.Font
        CancelButton = btnCancelar
        ClientSize = New Size(1400, 860)
        Controls.Add(pnlDerecho)
        Controls.Add(pnlIzquierdo)
        MinimizeBox = False
        MinimumSize = New Size(1000, 760)
        Name = "Layering_Form"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Layers and Occlusion"
        CType(grilla, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudMargen, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudDirecciones, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudSeparacion, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudExtension, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudAngulo, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudGrosor, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudVueltas, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudPasadas, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudAbertura, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudUmbral, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudLuz, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudRasante, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudHolgura, System.ComponentModel.ISupportInitialize).EndInit()
        CType(nudOrigen, System.ComponentModel.ISupportInitialize).EndInit()
        grpVista.ResumeLayout(False)
        grpVista.PerformLayout()
        tblVista.ResumeLayout(False)
        tblVista.PerformLayout()
        grpRender.ResumeLayout(False)
        grpRender.PerformLayout()
        pnlDerecho.ResumeLayout(False)
        pnlDerecho.PerformLayout()
        grpFin.ResumeLayout(False)
        grpFin.PerformLayout()
        tabMeter.ResumeLayout(False)
        tabMeter.PerformLayout()
        tabRayos.ResumeLayout(False)
        tabRayos.PerformLayout()
        grpAsoma.ResumeLayout(False)
        grpAsoma.PerformLayout()
        grpTapado.ResumeLayout(False)
        grpTapado.PerformLayout()
        tabQue.ResumeLayout(False)
        tabQue.PerformLayout()
        tabAjustes.ResumeLayout(False)
        tabAjustes.PerformLayout()
        pnlBotones.ResumeLayout(False)
        pnlBotones.PerformLayout()
        grpPrendas.ResumeLayout(False)
        grpPrendas.PerformLayout()
        pnlIzquierdo.ResumeLayout(False)
        pnlIzquierdo.PerformLayout()
        ResumeLayout(False)
    End Sub

    Friend WithEvents pnlIzquierdo As Panel
    Friend WithEvents grpPrendas As GroupBox
    Friend WithEvents grilla As DataGridView
    Friend WithEvents colCapa As DataGridViewTextBoxColumn
    Friend WithEvents colForma As DataGridViewTextBoxColumn
    Friend WithEvents colCambia As DataGridViewCheckBoxColumn
    Friend WithEvents colTapa As DataGridViewCheckBoxColumn
    Friend WithEvents colOculta As DataGridViewCheckBoxColumn
    Friend WithEvents colResultado As DataGridViewTextBoxColumn
    Friend WithEvents pnlBotones As Panel
    Friend WithEvents btnAfuera As Button
    Friend WithEvents btnAdentro As Button
    Friend WithEvents btnJunta As Button
    Friend WithEvents btnTodas As Button
    Friend WithEvents btnSoloElegidas As Button
    Friend WithEvents lblDetalle As Label
    Friend WithEvents tabAjustes As TabControl
    Friend WithEvents tabQue As TabPage
    Friend WithEvents tabRayos As TabPage
    Friend WithEvents grpTapado As GroupBox
    Friend WithEvents lblTapado As Label
    Friend WithEvents cboTapado As ComboBox
    Friend WithEvents lblMargen As Label
    Friend WithEvents nudMargen As NumericUpDown
    Friend WithEvents grpAsoma As GroupBox
    Friend WithEvents chkMeter As CheckBox
    Friend WithEvents lblMeterPista As Label
    Friend WithEvents tabMeter As TabPage
    Friend WithEvents lblSeparacion As Label
    Friend WithEvents nudSeparacion As NumericUpDown
    Friend WithEvents lblSeparacionPista As Label
    Friend WithEvents lblExtension As Label
    Friend WithEvents nudExtension As NumericUpDown
    Friend WithEvents lblExtensionPista As Label
    Friend WithEvents lblAngulo As Label
    Friend WithEvents nudAngulo As NumericUpDown
    Friend WithEvents lblAnguloPista As Label
    Friend WithEvents lblGrosor As Label
    Friend WithEvents nudGrosor As NumericUpDown
    Friend WithEvents lblGrosorPista As Label
    Friend WithEvents lblVueltas As Label
    Friend WithEvents nudVueltas As NumericUpDown
    Friend WithEvents lblVueltasPista As Label
    Friend WithEvents lblPasadas As Label
    Friend WithEvents nudPasadas As NumericUpDown
    Friend WithEvents chkEnPose As CheckBox
    Friend WithEvents lblPasadasPista As Label
    Friend WithEvents chkPegadas As CheckBox
    Friend WithEvents lblPegadasPista As Label
    Friend WithEvents chkPesos As CheckBox
    Friend WithEvents lblPesosPista As Label
    Friend WithEvents lblCalidad As Label
    Friend WithEvents nudDirecciones As NumericUpDown
    Friend WithEvents lblCalidadPista As Label
    Friend WithEvents lblAbertura As Label
    Friend WithEvents nudAbertura As NumericUpDown
    Friend WithEvents lblAberturaPista As Label
    Friend WithEvents lblUmbral As Label
    Friend WithEvents nudUmbral As NumericUpDown
    Friend WithEvents lblUmbralPista As Label
    Friend WithEvents lblLuz As Label
    Friend WithEvents nudLuz As NumericUpDown
    Friend WithEvents lblLuzPista As Label
    Friend WithEvents lblRasante As Label
    Friend WithEvents nudRasante As NumericUpDown
    Friend WithEvents lblRasantePista As Label
    Friend WithEvents lblHolgura As Label
    Friend WithEvents nudHolgura As NumericUpDown
    Friend WithEvents lblHolguraPista As Label
    Friend WithEvents lblOrigen As Label
    Friend WithEvents nudOrigen As NumericUpDown
    Friend WithEvents lblOrigenPista As Label
    Friend WithEvents btnRestaura As Button
    Friend WithEvents grpFin As GroupBox
    Friend WithEvents lblEstado As Label
    Friend WithEvents barra As ProgressBar
    Friend WithEvents btnCalcular As Button
    Friend WithEvents btnAceptar As Button
    Friend WithEvents btnCancelar As Button
    Friend WithEvents pnlDerecho As Panel
    Friend WithEvents grpRender As GroupBox
    Friend WithEvents pnlPreview As Panel
    Friend WithEvents tblVista As TableLayoutPanel
    Friend WithEvents lblPreset As Label
    Friend WithEvents cboPreset As ComboBox
    Friend WithEvents lblPose As Label
    Friend WithEvents cboPose As ComboBox
    Friend WithEvents optAntes As RadioButton
    Friend WithEvents optDespues As RadioButton
    Friend WithEvents grpVista As GroupBox
    Friend WithEvents chkResalta As CheckBox
    Friend WithEvents btnCamara As Button
End Class
