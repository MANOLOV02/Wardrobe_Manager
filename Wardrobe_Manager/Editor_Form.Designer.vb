' Version Uploaded of Wardrobe 3.2.0
<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class Editor_Form
    ' Hereda de FO4_Base_Library.IconFormBase, que aporta los ImageList compartidos IconsSmall
    ' (16x16) e IconsLarge (24x24): los iconos viven UNA sola vez, en el resx de ese formulario
    ' base, y no en el de este. El formulario base no tiene controles ni fija Size/Text/AutoScale,
    ' asi que heredar de el no cambia el aspecto de nada. Ver el remarks de IconFormBase.vb.
    ' ⛔ Todo va por ImageKey y NUNCA por ImageIndex: el orden del ImageList compartido no es el
    ' que tenia el ImageList1 de este formulario, y ademas cambia al agregar iconos.
    Inherits FO4_Base_Library.IconFormBase

    'UserControl reemplaza a Dispose para limpiar la lista de componentes.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Requerido por el Dise�ador de Windows Forms
    Private components As System.ComponentModel.IContainer

    'NOTA: el Dise�ador de Windows Forms necesita el siguiente procedimiento
    'Se puede modificar usando el Dise�ador de Windows Forms.  
    'No lo modifique con el editor de c�digo.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        components = New ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(Editor_Form))
        GroupBox6 = New GroupBox()
        ButtonRemoveSHape = New Button()
        ButtonRenameShape = New Button()
        TableLayoutPanel1 = New TableLayoutPanel()
        Label18 = New Label()
        LabelSkeletonOffset = New Label()
        RenderCheckVertexColors = New CheckBox()
        RenderCheckHide = New CheckBox()
        RenderCheckcolors = New CheckBox()
        RenderCheckWeights = New CheckBox()
        RenderCheckZap = New CheckBox()
        RenderCheckMasks = New CheckBox()
        RenderCheckWireframe = New CheckBox()
        RenderCheckTexture = New CheckBox()
        Label16 = New Label()
        TrackBar1 = New TinySliderTextBox()
        ColorComboBox1 = New ColorComboBox()
        ComboBoxShapes = New ComboBox()
        Label11 = New Label()
        GrayScaleTrackbar1 = New GrayScaleTrackbar()
        Label14 = New Label()
        CheckBox2 = New CheckBox()
        PropertyGrid1 = New PropertyGrid()
        Label13 = New Label()
        MaterialPathTextbox = New TextBox()
        ComboBoxMaterials = New ComboBox()
        Label12 = New Label()
        GroupBox5 = New GroupBox()
        Button10 = New Button()
        CheckBoxGenweight = New CheckBox()
        CheckBoxPreventMorph = New CheckBox()
        CheckBoxZappedShapes = New CheckBox()
        Button7 = New Button()
        ButtonRemovePhysics = New Button()
        Label10 = New Label()
        HHNumericUpDown = New NumericUpDown()
        Label9 = New Label()
        OutFilTextbox = New TextBox()
        Label8 = New Label()
        OutDirTextbox = New TextBox()
        GroupBox1 = New GroupBox()
        Label34 = New Label()
        ButonMatBackToOriginal = New Button()
        ButtonMakeGradient = New Button()
        Label6 = New Label()
        ButtonCopyPath = New Button()
        TableLayoutPanel3 = New TableLayoutPanel()
        ButtonMatCancel = New Button()
        ButtonMatSaveAs = New Button()
        ButtonMatSave = New Button()
        ButtonMatLoad = New Button()
        GroupBox2 = New GroupBox()
        TableLayoutPanel2 = New TableLayoutPanel()
        ButtonSave = New Button()
        ButtonCancel = New Button()
        Panel1 = New Panel()
        Label7 = New Label()
        ComboBoxPresets = New ComboBox()
        TabControl1 = New TabControl()
        TabPage1 = New TabPage()
        TabPage2 = New TabPage()
        GroupBox3 = New GroupBox()
        GroupBox8 = New GroupBox()
        ButtonShrinkMask = New Button()
        ButtonClearZap = New Button()
        DeleteZap = New Button()
        ButtonGrowMask = New Button()
        GroupBoxZaps = New GroupBox()
        CheckBoxInflate = New CheckBox()
        Label5 = New Label()
        Label4 = New Label()
        Label3 = New Label()
        IncrementalCheck = New CheckBox()
        Fix_Z = New NumericUpDown()
        Fix_Y = New NumericUpDown()
        Fix_X = New NumericUpDown()
        Zap_Fix = New RadioButton()
        Zap_Zap = New RadioButton()
        ZapInverted = New CheckBox()
        ZapCreate = New Button()
        ZapExclude = New Button()
        ZapInclude = New Button()
        ZapLoad = New Button()
        ListView2 = New ListView()
        Zap = New ColumnHeader()
        ColumnHeader2 = New ColumnHeader()
        GroupBox7 = New GroupBox()
        ButtonClickAll = New Button()
        ComboBoxAllXYZ = New ComboBox()
        RadioButton2 = New RadioButton()
        RadioButton1 = New RadioButton()
        ButtonInvertMask = New Button()
        ButtonUnmaskAll = New Button()
        ButtonMaskAll = New Button()
        GroupBox4 = New GroupBox()
        Label2 = New Label()
        NumericUpDown2 = New NumericUpDown()
        ButtonUnmaskByBones = New Button()
        ButtonMaskByBones = New Button()
        Label1 = New Label()
        NumericUpDown1 = New NumericUpDown()
        ListView1 = New ListView()
        Bone = New ColumnHeader()
        Vertices = New ColumnHeader()
        TabPage3 = New TabPage()
        SplitContainer1 = New SplitContainer()
        Panel2 = New Panel()
        TableLayoutPanel4 = New TableLayoutPanel()
        TableLayoutPanel5 = New TableLayoutPanel()
        CheckBoxIncGroups = New CheckBox()
        CheckBoxIncNIF = New CheckBox()
        ButtonCancelPreset = New Button()
        ButtonSaveAsPreset = New Button()
        ButtonSavePreset = New Button()
        CheckBoxIncSlid = New CheckBox()
        ButtondelPreset = New Button()
        TabPage4 = New TabPage()
        GroupBox9 = New GroupBox()
        ButtonReloadBonePose = New Button()
        ButtonClearPoseTransforms = New Button()
        ButtonClearBoneTransform = New Button()
        ButtonReloadPose = New Button()
        TableLayoutPanel6 = New TableLayoutPanel()
        PoseUnBakeShapeButton = New Button()
        PoseBakeShapeButton = New Button()
        CheckBoxSaveSAF = New CheckBox()
        PoseUnBakeButton = New Button()
        PoseBakeButton = New Button()
        PoseSaveAsButton = New Button()
        PoseSaveButton = New Button()
        PoseDeleteButton = New Button()
        GroupBox10 = New GroupBox()
        TrackBar8 = New TinySliderTextBox()
        TrackBar7 = New TinySliderTextBox()
        TrackBar6 = New TinySliderTextBox()
        TrackBar5 = New TinySliderTextBox()
        TrackBar4 = New TinySliderTextBox()
        TrackBar3 = New TinySliderTextBox()
        TrackBar2 = New TinySliderTextBox()
        Label25 = New Label()
        Label24 = New Label()
        Label23 = New Label()
        Label22 = New Label()
        Label21 = New Label()
        Label20 = New Label()
        Label19 = New Label()
        TreeViewSkeleton = New TreeView()
        TabPage5 = New TabPage()
        btnMakeHelper = New Button()
        btnConvertToRenderable = New Button()
        ButtonMaskOccluded = New Button()
        ButtonConform = New Button()
        ButtonSplitShape = New Button()
        ButtonMergeShapes = New Button()
        btnConvertShader = New Button()
        ButtonCloneShape = New Button()
        LabelConvertShaderMotivo = New Label()
        SingleBoneCheck = New CheckBox()
        NumericMaskRadius = New NumericUpDown()
        Label17 = New Label()
        RecalculateNormalsCheck = New CheckBox()
        Label15 = New Label()
        ComboBoxPoses = New ComboBox()
        GroupBox11 = New GroupBox()
        CheckBoxRenderFloor = New CheckBox()
        Button9 = New Button()
        GroupBox12 = New GroupBox()
        Label28 = New Label()
        TextBox2 = New TextBox()
        GroupBox13 = New GroupBox()
        ButtonRenderScreenshot = New Button()
        ComboBoxSize = New ComboBox()
        ToolTip1 = New ToolTip(components)
        GroupBox6.SuspendLayout()
        TableLayoutPanel1.SuspendLayout()
        CType(GrayScaleTrackbar1, ComponentModel.ISupportInitialize).BeginInit()
        GroupBox5.SuspendLayout()
        CType(HHNumericUpDown, ComponentModel.ISupportInitialize).BeginInit()
        GroupBox1.SuspendLayout()
        TableLayoutPanel3.SuspendLayout()
        GroupBox2.SuspendLayout()
        TableLayoutPanel2.SuspendLayout()
        TabControl1.SuspendLayout()
        TabPage1.SuspendLayout()
        TabPage2.SuspendLayout()
        GroupBox3.SuspendLayout()
        GroupBox8.SuspendLayout()
        GroupBoxZaps.SuspendLayout()
        CType(Fix_Z, ComponentModel.ISupportInitialize).BeginInit()
        CType(Fix_Y, ComponentModel.ISupportInitialize).BeginInit()
        CType(Fix_X, ComponentModel.ISupportInitialize).BeginInit()
        GroupBox7.SuspendLayout()
        GroupBox4.SuspendLayout()
        CType(NumericUpDown2, ComponentModel.ISupportInitialize).BeginInit()
        CType(NumericUpDown1, ComponentModel.ISupportInitialize).BeginInit()
        TabPage3.SuspendLayout()
        CType(SplitContainer1, ComponentModel.ISupportInitialize).BeginInit()
        SplitContainer1.Panel1.SuspendLayout()
        SplitContainer1.Panel2.SuspendLayout()
        SplitContainer1.SuspendLayout()
        Panel2.SuspendLayout()
        TableLayoutPanel5.SuspendLayout()
        TabPage4.SuspendLayout()
        GroupBox9.SuspendLayout()
        TableLayoutPanel6.SuspendLayout()
        GroupBox10.SuspendLayout()
        TabPage5.SuspendLayout()
        CType(NumericMaskRadius, ComponentModel.ISupportInitialize).BeginInit()
        GroupBox11.SuspendLayout()
        GroupBox12.SuspendLayout()
        GroupBox13.SuspendLayout()
        SuspendLayout()
        ' 
        ' GroupBox6
        ' 
        GroupBox6.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox6.Controls.Add(ButtonRemoveSHape)
        GroupBox6.Controls.Add(ButtonRenameShape)
        GroupBox6.Controls.Add(TableLayoutPanel1)
        GroupBox6.Controls.Add(ComboBoxShapes)
        GroupBox6.Controls.Add(Label11)
        GroupBox6.Location = New Point(10, 106)
        GroupBox6.Name = "GroupBox6"
        GroupBox6.Size = New Size(719, 159)
        GroupBox6.TabIndex = 3
        GroupBox6.TabStop = False
        GroupBox6.Text = "Shape"
        ' 
        ' ButtonRemoveSHape
        ' 
        ButtonRemoveSHape.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonRemoveSHape.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonRemoveSHape.ImageIndex = 0
        ButtonRemoveSHape.Location = New Point(622, 19)
        ButtonRemoveSHape.Name = "ButtonRemoveSHape"
        ButtonRemoveSHape.Size = New Size(83, 23)
        ButtonRemoveSHape.TabIndex = 7
        ButtonRemoveSHape.Text = "Remove"
        ButtonRemoveSHape.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonRemoveSHape, "Remove the currently selected shape from the project.")
        ButtonRemoveSHape.UseVisualStyleBackColor = True
        ' 
        ' ButtonRenameShape
        ' 
        ButtonRenameShape.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonRenameShape.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonRenameShape.Location = New Point(533, 19)
        ButtonRenameShape.Name = "ButtonRenameShape"
        ButtonRenameShape.Size = New Size(83, 23)
        ButtonRenameShape.TabIndex = 6
        ButtonRenameShape.Text = "Rename"
        ButtonRenameShape.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonRenameShape, "Rename the currently selected shape: mesh, morphs, material, animation and physics references.")
        ButtonRenameShape.UseVisualStyleBackColor = True
        ' 
        ' TableLayoutPanel1
        ' 
        TableLayoutPanel1.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        TableLayoutPanel1.ColumnCount = 4
        TableLayoutPanel1.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel1.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel1.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel1.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel1.Controls.Add(Label18, 2, 2)
        TableLayoutPanel1.Controls.Add(RenderCheckVertexColors, 2, 1)
        TableLayoutPanel1.Controls.Add(RenderCheckHide, 3, 1)
        TableLayoutPanel1.Controls.Add(RenderCheckcolors, 1, 1)
        TableLayoutPanel1.Controls.Add(RenderCheckWeights, 0, 1)
        TableLayoutPanel1.Controls.Add(RenderCheckZap, 3, 0)
        TableLayoutPanel1.Controls.Add(RenderCheckMasks, 2, 0)
        TableLayoutPanel1.Controls.Add(RenderCheckWireframe, 0, 0)
        TableLayoutPanel1.Controls.Add(RenderCheckTexture, 1, 0)
        TableLayoutPanel1.Controls.Add(Label16, 0, 2)
        TableLayoutPanel1.Controls.Add(TrackBar1, 3, 2)
        TableLayoutPanel1.Controls.Add(ColorComboBox1, 1, 2)
        TableLayoutPanel1.Controls.Add(LabelSkeletonOffset, 0, 3)
        TableLayoutPanel1.SetColumnSpan(LabelSkeletonOffset, 4)
        TableLayoutPanel1.Location = New Point(7, 48)
        TableLayoutPanel1.Name = "TableLayoutPanel1"
        TableLayoutPanel1.RowCount = 4
        TableLayoutPanel1.RowStyles.Add(New RowStyle(SizeType.Absolute, 26F))
        TableLayoutPanel1.RowStyles.Add(New RowStyle(SizeType.Absolute, 26F))
        TableLayoutPanel1.RowStyles.Add(New RowStyle(SizeType.Absolute, 26F))
        TableLayoutPanel1.RowStyles.Add(New RowStyle(SizeType.Absolute, 26F))
        TableLayoutPanel1.Size = New Size(698, 105)
        TableLayoutPanel1.TabIndex = 4
        ' 
        ' Label18
        ' 
        Label18.Dock = DockStyle.Fill
        Label18.Location = New Point(351, 52)
        Label18.Name = "Label18"
        Label18.Size = New Size(168, 26)
        Label18.TabIndex = 15
        Label18.Text = "Wireframe Alpha"
        Label18.TextAlign = ContentAlignment.MiddleRight
        ' 
        ' LabelSkeletonOffset
        ' 
        LabelSkeletonOffset.Dock = DockStyle.Fill
        LabelSkeletonOffset.Name = "LabelSkeletonOffset"
        LabelSkeletonOffset.TabIndex = 16
        LabelSkeletonOffset.Text = ""
        LabelSkeletonOffset.TextAlign = ContentAlignment.MiddleLeft
        ToolTip1.SetToolTip(LabelSkeletonOffset, "How far the chosen skeleton moves this shape from the bind pose its file declares (largest vertex distance, in units).")
        ' 
        ' RenderCheckVertexColors
        ' 
        RenderCheckVertexColors.AutoSize = True
        RenderCheckVertexColors.Checked = True
        RenderCheckVertexColors.CheckState = CheckState.Checked
        RenderCheckVertexColors.Dock = DockStyle.Fill
        RenderCheckVertexColors.Location = New Point(351, 29)
        RenderCheckVertexColors.Name = "RenderCheckVertexColors"
        RenderCheckVertexColors.Size = New Size(168, 20)
        RenderCheckVertexColors.TabIndex = 13
        RenderCheckVertexColors.Text = "Vertex colors"
        ToolTip1.SetToolTip(RenderCheckVertexColors, "Force vertex colors OFF for debug (unchecked).")
        RenderCheckVertexColors.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckHide
        ' 
        RenderCheckHide.AutoSize = True
        RenderCheckHide.Dock = DockStyle.Fill
        RenderCheckHide.Location = New Point(525, 29)
        RenderCheckHide.Name = "RenderCheckHide"
        RenderCheckHide.Size = New Size(170, 20)
        RenderCheckHide.TabIndex = 12
        RenderCheckHide.Text = "Hide"
        ToolTip1.SetToolTip(RenderCheckHide, "Hide the current shape in preview.")
        RenderCheckHide.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckcolors
        ' 
        RenderCheckcolors.AutoSize = True
        RenderCheckcolors.Dock = DockStyle.Fill
        RenderCheckcolors.Enabled = False
        RenderCheckcolors.Location = New Point(177, 29)
        RenderCheckcolors.Name = "RenderCheckcolors"
        RenderCheckcolors.Size = New Size(168, 20)
        RenderCheckcolors.TabIndex = 10
        RenderCheckcolors.Text = "Has Vertex Colors"
        ToolTip1.SetToolTip(RenderCheckcolors, "Indicate whether the shape contains vertex colors.")
        RenderCheckcolors.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckWeights
        ' 
        RenderCheckWeights.AutoSize = True
        RenderCheckWeights.Dock = DockStyle.Fill
        RenderCheckWeights.Location = New Point(3, 29)
        RenderCheckWeights.Name = "RenderCheckWeights"
        RenderCheckWeights.Size = New Size(168, 20)
        RenderCheckWeights.TabIndex = 9
        RenderCheckWeights.Text = "Weights"
        ToolTip1.SetToolTip(RenderCheckWeights, "Show vertex weights in preview.")
        RenderCheckWeights.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckZap
        ' 
        RenderCheckZap.AutoSize = True
        RenderCheckZap.Dock = DockStyle.Fill
        RenderCheckZap.Location = New Point(525, 3)
        RenderCheckZap.Name = "RenderCheckZap"
        RenderCheckZap.Size = New Size(170, 20)
        RenderCheckZap.TabIndex = 8
        RenderCheckZap.Text = "Zaps"
        ToolTip1.SetToolTip(RenderCheckZap, "Apply zaps and fixes in preview.")
        RenderCheckZap.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckMasks
        ' 
        RenderCheckMasks.AutoSize = True
        RenderCheckMasks.Dock = DockStyle.Fill
        RenderCheckMasks.Location = New Point(351, 3)
        RenderCheckMasks.Name = "RenderCheckMasks"
        RenderCheckMasks.Size = New Size(168, 20)
        RenderCheckMasks.TabIndex = 7
        RenderCheckMasks.Text = "Mask"
        ToolTip1.SetToolTip(RenderCheckMasks, "Show the current vertex mask overlay.")
        RenderCheckMasks.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckWireframe
        ' 
        RenderCheckWireframe.AutoSize = True
        RenderCheckWireframe.Dock = DockStyle.Fill
        RenderCheckWireframe.Location = New Point(3, 3)
        RenderCheckWireframe.Name = "RenderCheckWireframe"
        RenderCheckWireframe.Size = New Size(168, 20)
        RenderCheckWireframe.TabIndex = 6
        RenderCheckWireframe.Text = "Wireframe"
        ToolTip1.SetToolTip(RenderCheckWireframe, "Show the current shape as wireframe.")
        RenderCheckWireframe.UseVisualStyleBackColor = True
        ' 
        ' RenderCheckTexture
        ' 
        RenderCheckTexture.AutoSize = True
        RenderCheckTexture.Dock = DockStyle.Fill
        RenderCheckTexture.Location = New Point(177, 3)
        RenderCheckTexture.Name = "RenderCheckTexture"
        RenderCheckTexture.Size = New Size(168, 20)
        RenderCheckTexture.TabIndex = 5
        RenderCheckTexture.Text = "Texture"
        ToolTip1.SetToolTip(RenderCheckTexture, "Show textured rendering for the current shape.")
        RenderCheckTexture.UseVisualStyleBackColor = True
        ' 
        ' Label16
        ' 
        Label16.Dock = DockStyle.Fill
        Label16.Location = New Point(3, 52)
        Label16.Name = "Label16"
        Label16.Size = New Size(168, 26)
        Label16.TabIndex = 8
        Label16.Text = "Wireframe color"
        Label16.TextAlign = ContentAlignment.MiddleRight
        ' 
        ' TrackBar1
        ' 
        TrackBar1.AccentColor = SystemColors.HotTrack
        TrackBar1.BackColor = SystemColors.Control
        TrackBar1.DisplayFormat = "0.00%"
        TrackBar1.Dock = DockStyle.Fill
        TrackBar1.Enabled = False
        TrackBar1.InputScale = 0.01R
        TrackBar1.LargeChange = 0.1R
        TrackBar1.Location = New Point(525, 55)
        TrackBar1.Maximum = 1R
        TrackBar1.MinimumSize = New Size(100, 24)
        TrackBar1.Name = "TrackBar1"
        TrackBar1.Size = New Size(170, 24)
        TrackBar1.SmallChange = 0.05R
        TrackBar1.TabIndex = 16
        TrackBar1.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar1.ThumbColor = SystemColors.HotTrack
        TrackBar1.ThumbRadius = 4F
        TrackBar1.TickFrequency = 0.25R
        ToolTip1.SetToolTip(TrackBar1, "Adjust wireframe opacity.")
        TrackBar1.TrackColor = SystemColors.ControlDark
        TrackBar1.Value = 0.5R
        ' 
        ' ColorComboBox1
        ' 
        ColorComboBox1.Dibuja = False
        ColorComboBox1.Dock = DockStyle.Fill
        ColorComboBox1.DrawMode = DrawMode.OwnerDrawFixed
        ColorComboBox1.DropDownStyle = ComboBoxStyle.DropDownList
        ColorComboBox1.FormattingEnabled = True
        ColorComboBox1.Location = New Point(177, 55)
        ColorComboBox1.Name = "ColorComboBox1"
        ColorComboBox1.SelectedColor = Color.Black
        ColorComboBox1.Size = New Size(168, 24)
        ColorComboBox1.TabIndex = 17
        ToolTip1.SetToolTip(ColorComboBox1, "Set the wireframe color for the current shape.")
        ' 
        ' ComboBoxShapes
        ' 
        ComboBoxShapes.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ComboBoxShapes.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBoxShapes.FormattingEnabled = True
        ComboBoxShapes.Location = New Point(136, 19)
        ComboBoxShapes.Name = "ComboBoxShapes"
        ComboBoxShapes.Size = New Size(391, 23)
        ComboBoxShapes.TabIndex = 3
        ToolTip1.SetToolTip(ComboBoxShapes, "Select the shape to edit.")
        ' 
        ' Label11
        ' 
        Label11.Location = New Point(6, 19)
        Label11.Name = "Label11"
        Label11.Size = New Size(124, 23)
        Label11.TabIndex = 2
        Label11.Text = "Shape"
        Label11.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' GrayScaleTrackbar1
        ' 
        GrayScaleTrackbar1.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GrayScaleTrackbar1.BackColor = SystemColors.Control
        GrayScaleTrackbar1.BorderStyle = BorderStyle.FixedSingle
        GrayScaleTrackbar1.Enabled = False
        GrayScaleTrackbar1.Location = New Point(136, 80)
        GrayScaleTrackbar1.Maximum = 100
        GrayScaleTrackbar1.Minimum = 0
        GrayScaleTrackbar1.Name = "GrayScaleTrackbar1"
        GrayScaleTrackbar1.Size = New Size(498, 23)
        GrayScaleTrackbar1.TabIndex = 12
        GrayScaleTrackbar1.TabStop = False
        ToolTip1.SetToolTip(GrayScaleTrackbar1, "Adjust grayscale palette preview for the selected material.")
        GrayScaleTrackbar1.Value = 50
        ' 
        ' Label14
        ' 
        Label14.Location = New Point(7, 80)
        Label14.Name = "Label14"
        Label14.Size = New Size(103, 23)
        Label14.TabIndex = 11
        Label14.Text = "GrayScale Palette"
        Label14.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' CheckBox2
        ' 
        CheckBox2.AutoSize = True
        CheckBox2.Location = New Point(10, 109)
        CheckBox2.Name = "CheckBox2"
        CheckBox2.Size = New Size(207, 19)
        CheckBox2.TabIndex = 9
        CheckBox2.Text = "Advance material edit (be carefull)"
        ToolTip1.SetToolTip(CheckBox2, "Enable advanced material editing. Use with care.")
        CheckBox2.UseVisualStyleBackColor = True
        ' 
        ' PropertyGrid1
        ' 
        PropertyGrid1.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        PropertyGrid1.Enabled = False
        PropertyGrid1.HelpVisible = False
        PropertyGrid1.Location = New Point(6, 134)
        PropertyGrid1.Name = "PropertyGrid1"
        PropertyGrid1.Size = New Size(688, 394)
        PropertyGrid1.TabIndex = 8
        PropertyGrid1.ToolbarVisible = False
        ToolTip1.SetToolTip(PropertyGrid1, "Edit material properties for the current shape.")
        ' 
        ' Label13
        ' 
        Label13.Location = New Point(6, 22)
        Label13.Name = "Label13"
        Label13.Size = New Size(124, 23)
        Label13.TabIndex = 7
        Label13.Text = "Material path"
        Label13.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' MaterialPathTextbox
        ' 
        MaterialPathTextbox.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        MaterialPathTextbox.Location = New Point(136, 22)
        MaterialPathTextbox.Name = "MaterialPathTextbox"
        MaterialPathTextbox.ReadOnly = True
        MaterialPathTextbox.Size = New Size(498, 23)
        MaterialPathTextbox.TabIndex = 6
        ToolTip1.SetToolTip(MaterialPathTextbox, "Shows the folder of the current material.")
        ' 
        ' ComboBoxMaterials
        ' 
        ComboBoxMaterials.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ComboBoxMaterials.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBoxMaterials.FormattingEnabled = True
        ComboBoxMaterials.Location = New Point(136, 51)
        ComboBoxMaterials.Name = "ComboBoxMaterials"
        ComboBoxMaterials.Size = New Size(498, 23)
        ComboBoxMaterials.TabIndex = 5
        ToolTip1.SetToolTip(ComboBoxMaterials, "Select the material assigned to the current shape.")
        ' 
        ' Label12
        ' 
        Label12.Location = New Point(7, 51)
        Label12.Name = "Label12"
        Label12.Size = New Size(68, 23)
        Label12.TabIndex = 4
        Label12.Text = "Material"
        Label12.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' GroupBox5
        ' 
        GroupBox5.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox5.Controls.Add(Button10)
        GroupBox5.Controls.Add(CheckBoxGenweight)
        GroupBox5.Controls.Add(CheckBoxPreventMorph)
        GroupBox5.Controls.Add(CheckBoxZappedShapes)
        GroupBox5.Controls.Add(Button7)
        GroupBox5.Controls.Add(ButtonRemovePhysics)
        GroupBox5.Controls.Add(Label10)
        GroupBox5.Controls.Add(HHNumericUpDown)
        GroupBox5.Controls.Add(Label9)
        GroupBox5.Controls.Add(OutFilTextbox)
        GroupBox5.Controls.Add(Label8)
        GroupBox5.Controls.Add(OutDirTextbox)
        GroupBox5.Location = New Point(10, -2)
        GroupBox5.Name = "GroupBox5"
        GroupBox5.Size = New Size(719, 103)
        GroupBox5.TabIndex = 2
        GroupBox5.TabStop = False
        ' 
        ' Button10
        ' 
        Button10.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        Button10.ImageIndex = 0
        Button10.Location = New Point(123, 74)
        Button10.Name = "Button10"
        Button10.Size = New Size(55, 24)
        Button10.TabIndex = 51
        Button10.Text = "auto"
        Button10.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(Button10, "Compute the high heel offset from the lowest point of the meshes.")
        Button10.UseVisualStyleBackColor = True
        ' 
        ' CheckBoxGenweight
        ' 
        CheckBoxGenweight.AutoSize = True
        CheckBoxGenweight.Location = New Point(574, 49)
        CheckBoxGenweight.Name = "CheckBoxGenweight"
        CheckBoxGenweight.Size = New Size(117, 19)
        CheckBoxGenweight.TabIndex = 21
        CheckBoxGenweight.Text = "Generate weights"
        ToolTip1.SetToolTip(CheckBoxGenweight, "Enable weight generation for this slider set.")
        CheckBoxGenweight.UseVisualStyleBackColor = True
        ' 
        ' CheckBoxPreventMorph
        ' 
        CheckBoxPreventMorph.AutoSize = True
        CheckBoxPreventMorph.Location = New Point(574, 78)
        CheckBoxPreventMorph.Name = "CheckBoxPreventMorph"
        CheckBoxPreventMorph.Size = New Size(124, 19)
        CheckBoxPreventMorph.TabIndex = 20
        CheckBoxPreventMorph.Text = "Prevent morph file"
        ToolTip1.SetToolTip(CheckBoxPreventMorph, "Set or clear the PreventMorphFile project flag.")
        CheckBoxPreventMorph.UseVisualStyleBackColor = True
        ' 
        ' CheckBoxZappedShapes
        ' 
        CheckBoxZappedShapes.AutoSize = True
        CheckBoxZappedShapes.Location = New Point(414, 78)
        CheckBoxZappedShapes.Name = "CheckBoxZappedShapes"
        CheckBoxZappedShapes.Size = New Size(135, 19)
        CheckBoxZappedShapes.TabIndex = 19
        CheckBoxZappedShapes.Text = "Keep Zapped Shapes"
        ToolTip1.SetToolTip(CheckBoxZappedShapes, "Keep shapes even when they are fully zapped.")
        CheckBoxZappedShapes.UseVisualStyleBackColor = True
        ' 
        ' Button7
        ' 
        Button7.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Button7.ImageIndex = 0
        Button7.Location = New Point(652, 19)
        Button7.Name = "Button7"
        Button7.Size = New Size(53, 23)
        Button7.TabIndex = 18
        Button7.Text = "Orig."
        Button7.TextImageRelation = TextImageRelation.ImageBeforeText
        Button7.UseVisualStyleBackColor = True
        ' 
        ' ButtonRemovePhysics
        ' 
        ButtonRemovePhysics.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonRemovePhysics.ImageIndex = 0
        ButtonRemovePhysics.Location = New Point(251, 75)
        ButtonRemovePhysics.Name = "ButtonRemovePhysics"
        ButtonRemovePhysics.Size = New Size(157, 23)
        ButtonRemovePhysics.TabIndex = 6
        ButtonRemovePhysics.Text = "Remove physics"
        ButtonRemovePhysics.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonRemovePhysics, "Remove all cloth physics from the current project. This cannot be undone.")
        ButtonRemovePhysics.UseVisualStyleBackColor = True
        ' 
        ' Label10
        ' 
        Label10.Location = New Point(7, 75)
        Label10.Name = "Label10"
        Label10.Size = New Size(111, 23)
        Label10.TabIndex = 5
        Label10.Text = "High heels offset"
        Label10.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' HHNumericUpDown
        ' 
        HHNumericUpDown.DecimalPlaces = 3
        HHNumericUpDown.Increment = New Decimal(New Integer() {5, 0, 0, 65536})
        HHNumericUpDown.Location = New Point(184, 74)
        HHNumericUpDown.Maximum = New Decimal(New Integer() {1000, 0, 0, 0})
        HHNumericUpDown.Minimum = New Decimal(New Integer() {1000, 0, 0, Integer.MinValue})
        HHNumericUpDown.Name = "HHNumericUpDown"
        HHNumericUpDown.Size = New Size(61, 23)
        HHNumericUpDown.TabIndex = 4
        HHNumericUpDown.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(HHNumericUpDown, "Set the High Heels offset stored with the project.")
        ' 
        ' Label9
        ' 
        Label9.Location = New Point(6, 46)
        Label9.Name = "Label9"
        Label9.Size = New Size(111, 23)
        Label9.TabIndex = 3
        Label9.Text = "Output file"
        Label9.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' OutFilTextbox
        ' 
        OutFilTextbox.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        OutFilTextbox.Location = New Point(123, 46)
        OutFilTextbox.Name = "OutFilTextbox"
        OutFilTextbox.Size = New Size(426, 23)
        OutFilTextbox.TabIndex = 2
        ToolTip1.SetToolTip(OutFilTextbox, "Set the project output file name.")
        ' 
        ' Label8
        ' 
        Label8.Location = New Point(6, 19)
        Label8.Name = "Label8"
        Label8.Size = New Size(111, 23)
        Label8.TabIndex = 1
        Label8.Text = "Output directory"
        Label8.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' OutDirTextbox
        ' 
        OutDirTextbox.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        OutDirTextbox.Location = New Point(123, 19)
        OutDirTextbox.Name = "OutDirTextbox"
        OutDirTextbox.Size = New Size(522, 23)
        OutDirTextbox.TabIndex = 0
        ToolTip1.SetToolTip(OutDirTextbox, "Set the project output directory.")
        ' 
        ' GroupBox1
        ' 
        GroupBox1.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox1.Controls.Add(Label34)
        GroupBox1.Controls.Add(ButonMatBackToOriginal)
        GroupBox1.Controls.Add(ButtonMakeGradient)
        GroupBox1.Controls.Add(Label6)
        GroupBox1.Controls.Add(ButtonCopyPath)
        GroupBox1.Controls.Add(TableLayoutPanel3)
        GroupBox1.Controls.Add(GrayScaleTrackbar1)
        GroupBox1.Controls.Add(MaterialPathTextbox)
        GroupBox1.Controls.Add(Label14)
        GroupBox1.Controls.Add(Label12)
        GroupBox1.Controls.Add(CheckBox2)
        GroupBox1.Controls.Add(ComboBoxMaterials)
        GroupBox1.Controls.Add(PropertyGrid1)
        GroupBox1.Controls.Add(Label13)
        GroupBox1.Location = New Point(3, 6)
        GroupBox1.Name = "GroupBox1"
        GroupBox1.Size = New Size(700, 574)
        GroupBox1.TabIndex = 4
        GroupBox1.TabStop = False
        GroupBox1.Text = "Material"
        ' 
        ' Label34
        ' 
        Label34.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label34.ForeColor = Color.Red
        Label34.Location = New Point(260, 106)
        Label34.Name = "Label34"
        Label34.Size = New Size(378, 23)
        Label34.TabIndex = 18
        Label34.Text = "For Skyrim several of these properties has no ingame-effect"
        Label34.TextAlign = ContentAlignment.MiddleCenter
        ' 
        ' ButonMatBackToOriginal
        ' 
        ButonMatBackToOriginal.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButonMatBackToOriginal.ImageIndex = 0
        ButonMatBackToOriginal.Location = New Point(640, 21)
        ButonMatBackToOriginal.Name = "ButonMatBackToOriginal"
        ButonMatBackToOriginal.Size = New Size(53, 23)
        ButonMatBackToOriginal.TabIndex = 17
        ButonMatBackToOriginal.Text = "Orig."
        ButonMatBackToOriginal.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButonMatBackToOriginal, "Restore the original material path for the current shape.")
        ButonMatBackToOriginal.UseVisualStyleBackColor = True
        ' 
        ' ButtonMakeGradient
        ' 
        ButtonMakeGradient.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMakeGradient.ImageIndex = 0
        ButtonMakeGradient.Location = New Point(641, 80)
        ButtonMakeGradient.Name = "ButtonMakeGradient"
        ButtonMakeGradient.Size = New Size(53, 23)
        ButtonMakeGradient.TabIndex = 16
        ButtonMakeGradient.Text = "Add"
        ButtonMakeGradient.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMakeGradient, "Assign the default Wardrobe Manager grayscale gradient material settings.")
        ButtonMakeGradient.UseVisualStyleBackColor = True
        ' 
        ' Label6
        ' 
        Label6.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label6.ForeColor = Color.Blue
        Label6.Location = New Point(81, 51)
        Label6.Name = "Label6"
        Label6.Size = New Size(51, 23)
        Label6.TabIndex = 15
        Label6.Text = "Loose"
        Label6.TextAlign = ContentAlignment.MiddleCenter
        ' 
        ' ButtonCopyPath
        ' 
        ButtonCopyPath.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonCopyPath.ImageIndex = 0
        ButtonCopyPath.Location = New Point(641, 51)
        ButtonCopyPath.Name = "ButtonCopyPath"
        ButtonCopyPath.Size = New Size(53, 23)
        ButtonCopyPath.TabIndex = 14
        ButtonCopyPath.Text = "Path"
        ButtonCopyPath.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonCopyPath, "Copy the current material path to the clipboard.")
        ButtonCopyPath.UseVisualStyleBackColor = True
        ' 
        ' TableLayoutPanel3
        ' 
        TableLayoutPanel3.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        TableLayoutPanel3.ColumnCount = 4
        TableLayoutPanel3.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel3.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel3.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel3.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel3.Controls.Add(ButtonMatCancel, 3, 0)
        TableLayoutPanel3.Controls.Add(ButtonMatSaveAs, 2, 0)
        TableLayoutPanel3.Controls.Add(ButtonMatSave, 1, 0)
        TableLayoutPanel3.Controls.Add(ButtonMatLoad, 0, 0)
        TableLayoutPanel3.Location = New Point(7, 534)
        TableLayoutPanel3.Name = "TableLayoutPanel3"
        TableLayoutPanel3.RowCount = 1
        TableLayoutPanel3.RowStyles.Add(New RowStyle(SizeType.Percent, 100F))
        TableLayoutPanel3.RowStyles.Add(New RowStyle(SizeType.Absolute, 20F))
        TableLayoutPanel3.Size = New Size(688, 31)
        TableLayoutPanel3.TabIndex = 13
        ' 
        ' ButtonMatCancel
        ' 
        ButtonMatCancel.Dock = DockStyle.Fill
        ButtonMatCancel.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMatCancel.ImageKey = "AgtActionFail"
        ButtonMatCancel.ImageList = IconsSmall
        ButtonMatCancel.Location = New Point(519, 3)
        ButtonMatCancel.Name = "ButtonMatCancel"
        ButtonMatCancel.Size = New Size(166, 25)
        ButtonMatCancel.TabIndex = 12
        ButtonMatCancel.Text = "Cancel"
        ButtonMatCancel.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMatCancel, "Discard unsaved material edits and reload the current material from disk.")
        ButtonMatCancel.UseVisualStyleBackColor = True
        ' 
        ' ButtonMatSaveAs
        ' 
        ButtonMatSaveAs.Dock = DockStyle.Fill
        ButtonMatSaveAs.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMatSaveAs.ImageKey = "FileSaveAs"
        ButtonMatSaveAs.ImageList = IconsSmall
        ButtonMatSaveAs.Location = New Point(347, 3)
        ButtonMatSaveAs.Name = "ButtonMatSaveAs"
        ButtonMatSaveAs.Size = New Size(166, 25)
        ButtonMatSaveAs.TabIndex = 11
        ButtonMatSaveAs.Text = "Save as..."
        ButtonMatSaveAs.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMatSaveAs, "Save the current material to a new file and assign it to the shape.")
        ButtonMatSaveAs.UseVisualStyleBackColor = True
        ' 
        ' ButtonMatSave
        ' 
        ButtonMatSave.Dock = DockStyle.Fill
        ButtonMatSave.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMatSave.ImageKey = "FileSave"
        ButtonMatSave.ImageList = IconsSmall
        ButtonMatSave.Location = New Point(175, 3)
        ButtonMatSave.Name = "ButtonMatSave"
        ButtonMatSave.Size = New Size(166, 25)
        ButtonMatSave.TabIndex = 10
        ButtonMatSave.Text = "Save"
        ButtonMatSave.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMatSave, "Save the current material back to its existing loose file.")
        ButtonMatSave.UseVisualStyleBackColor = True
        ' 
        ' ButtonMatLoad
        ' 
        ButtonMatLoad.Dock = DockStyle.Fill
        ButtonMatLoad.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMatLoad.ImageKey = "FileOpen"
        ButtonMatLoad.ImageList = IconsSmall
        ButtonMatLoad.Location = New Point(3, 3)
        ButtonMatLoad.Name = "ButtonMatLoad"
        ButtonMatLoad.Size = New Size(166, 25)
        ButtonMatLoad.TabIndex = 9
        ButtonMatLoad.Text = "Load"
        ButtonMatLoad.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMatLoad, "Load and assign a different material file.")
        ButtonMatLoad.UseVisualStyleBackColor = True
        ' 
        ' GroupBox2
        ' 
        GroupBox2.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox2.Controls.Add(TableLayoutPanel2)
        GroupBox2.Location = New Point(10, 881)
        GroupBox2.Name = "GroupBox2"
        GroupBox2.Size = New Size(719, 60)
        GroupBox2.TabIndex = 5
        GroupBox2.TabStop = False
        GroupBox2.Text = "Finish"
        ' 
        ' TableLayoutPanel2
        ' 
        TableLayoutPanel2.ColumnCount = 2
        TableLayoutPanel2.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50F))
        TableLayoutPanel2.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0000076F))
        TableLayoutPanel2.Controls.Add(ButtonSave, 0, 0)
        TableLayoutPanel2.Controls.Add(ButtonCancel, 1, 0)
        TableLayoutPanel2.Dock = DockStyle.Fill
        TableLayoutPanel2.Location = New Point(3, 19)
        TableLayoutPanel2.Name = "TableLayoutPanel2"
        TableLayoutPanel2.RowCount = 1
        TableLayoutPanel2.RowStyles.Add(New RowStyle(SizeType.Percent, 100F))
        TableLayoutPanel2.Size = New Size(713, 38)
        TableLayoutPanel2.TabIndex = 0
        ' 
        ' ButtonSave
        ' 
        ButtonSave.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ButtonSave.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonSave.ImageKey = "FileSave"
        ButtonSave.ImageList = IconsSmall
        ButtonSave.Location = New Point(3, 3)
        ButtonSave.Name = "ButtonSave"
        ButtonSave.Size = New Size(350, 32)
        ButtonSave.TabIndex = 8
        ButtonSave.Text = "Save to target"
        ButtonSave.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonSave, "Save all project edits to the target project files.")
        ButtonSave.UseVisualStyleBackColor = True
        ' 
        ' ButtonCancel
        ' 
        ButtonCancel.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ButtonCancel.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonCancel.ImageKey = "AgtActionFail"
        ButtonCancel.ImageList = IconsSmall
        ButtonCancel.Location = New Point(359, 3)
        ButtonCancel.Name = "ButtonCancel"
        ButtonCancel.Size = New Size(351, 32)
        ButtonCancel.TabIndex = 9
        ButtonCancel.Text = "Cancel all editions"
        ButtonCancel.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonCancel, "Close the editor and discard unsaved project edits.")
        ButtonCancel.UseVisualStyleBackColor = True
        ' 
        ' Panel1
        ' 
        Panel1.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        Panel1.AutoScroll = True
        Panel1.Location = New Point(6, 81)
        Panel1.Name = "Panel1"
        Panel1.Size = New Size(865, 718)
        Panel1.TabIndex = 6
        ' 
        ' Label7
        ' 
        Label7.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label7.Location = New Point(8, 14)
        Label7.Name = "Label7"
        Label7.Size = New Size(135, 29)
        Label7.TabIndex = 39
        Label7.Text = "Preset"
        Label7.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' ComboBoxPresets
        ' 
        ComboBoxPresets.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ComboBoxPresets.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBoxPresets.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ComboBoxPresets.FormattingEnabled = True
        ComboBoxPresets.Location = New Point(145, 14)
        ComboBoxPresets.Name = "ComboBoxPresets"
        ComboBoxPresets.Size = New Size(622, 29)
        ComboBoxPresets.TabIndex = 38
        ToolTip1.SetToolTip(ComboBoxPresets, "Select the preset sliders applied to preview and baking.")
        ' 
        ' TabControl1
        ' 
        TabControl1.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        TabControl1.Controls.Add(TabPage1)
        TabControl1.Controls.Add(TabPage2)
        TabControl1.Controls.Add(TabPage3)
        TabControl1.Controls.Add(TabPage4)
        TabControl1.Controls.Add(TabPage5)
        TabControl1.ImageList = IconsSmall
        TabControl1.Location = New Point(10, 271)
        TabControl1.Name = "TabControl1"
        TabControl1.SelectedIndex = 0
        TabControl1.Size = New Size(723, 604)
        TabControl1.TabIndex = 40
        ' 
        ' TabPage1
        ' 
        TabPage1.BackColor = SystemColors.Control
        TabPage1.Controls.Add(GroupBox1)
        TabPage1.ImageKey = "AgtForum"
        TabPage1.Location = New Point(4, 24)
        TabPage1.Name = "TabPage1"
        TabPage1.Padding = New Padding(3)
        TabPage1.Size = New Size(715, 576)
        TabPage1.TabIndex = 0
        TabPage1.Text = "Material and shader config"
        ' 
        ' TabPage2
        ' 
        TabPage2.BackColor = SystemColors.Control
        TabPage2.Controls.Add(GroupBox3)
        TabPage2.ImageKey = "Configure"
        TabPage2.Location = New Point(4, 24)
        TabPage2.Name = "TabPage2"
        TabPage2.Padding = New Padding(3)
        TabPage2.Size = New Size(715, 576)
        TabPage2.TabIndex = 1
        TabPage2.Text = "Bones and Masks"
        ' 
        ' GroupBox3
        ' 
        GroupBox3.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox3.Controls.Add(GroupBox8)
        GroupBox3.Controls.Add(GroupBox7)
        GroupBox3.Controls.Add(GroupBox4)
        GroupBox3.Controls.Add(ListView1)
        GroupBox3.Location = New Point(3, 6)
        GroupBox3.Name = "GroupBox3"
        GroupBox3.Size = New Size(704, 618)
        GroupBox3.TabIndex = 0
        GroupBox3.TabStop = False
        GroupBox3.Text = "Bones"
        ' 
        ' GroupBox8
        ' 
        GroupBox8.Controls.Add(ButtonShrinkMask)
        GroupBox8.Controls.Add(ButtonClearZap)
        GroupBox8.Controls.Add(DeleteZap)
        GroupBox8.Controls.Add(ButtonGrowMask)
        GroupBox8.Controls.Add(GroupBoxZaps)
        GroupBox8.Controls.Add(Zap_Fix)
        GroupBox8.Controls.Add(Zap_Zap)
        GroupBox8.Controls.Add(ZapInverted)
        GroupBox8.Controls.Add(ZapCreate)
        GroupBox8.Controls.Add(ZapExclude)
        GroupBox8.Controls.Add(ZapInclude)
        GroupBox8.Controls.Add(ZapLoad)
        GroupBox8.Controls.Add(ListView2)
        GroupBox8.Location = New Point(251, 163)
        GroupBox8.Name = "GroupBox8"
        GroupBox8.Size = New Size(439, 408)
        GroupBox8.TabIndex = 13
        GroupBox8.TabStop = False
        GroupBox8.Text = "Zaps and fixes"
        ' 
        ' ButtonShrinkMask
        ' 
        ButtonShrinkMask.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonShrinkMask.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonShrinkMask.ImageKey = "DbRemove"
        ButtonShrinkMask.ImageList = IconsSmall
        ButtonShrinkMask.Location = New Point(216, 379)
        ButtonShrinkMask.Name = "ButtonShrinkMask"
        ButtonShrinkMask.Size = New Size(211, 23)
        ButtonShrinkMask.TabIndex = 18
        ButtonShrinkMask.Text = "Shrink mask from adjacent"
        ButtonShrinkMask.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonShrinkMask, "Shrink the current mask by removing the outer adjacent ring.")
        ButtonShrinkMask.UseVisualStyleBackColor = True
        ' 
        ' ButtonClearZap
        ' 
        ButtonClearZap.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonClearZap.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonClearZap.ImageKey = "ButtonCancel"
        ButtonClearZap.ImageList = IconsSmall
        ButtonClearZap.Location = New Point(216, 257)
        ButtonClearZap.Name = "ButtonClearZap"
        ButtonClearZap.Size = New Size(211, 23)
        ButtonClearZap.TabIndex = 17
        ButtonClearZap.Text = "Clear all data from selected"
        ButtonClearZap.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonClearZap, "Clear all vertex data from the selected zap or fix slider.")
        ButtonClearZap.UseVisualStyleBackColor = True
        ' 
        ' DeleteZap
        ' 
        DeleteZap.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        DeleteZap.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        DeleteZap.ImageKey = "AgtActionFail"
        DeleteZap.ImageList = IconsSmall
        DeleteZap.Location = New Point(4, 379)
        DeleteZap.Name = "DeleteZap"
        DeleteZap.Size = New Size(206, 23)
        DeleteZap.TabIndex = 14
        DeleteZap.Text = "Delete selected slider"
        DeleteZap.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(DeleteZap, "Delete the selected zap or fix slider.")
        DeleteZap.UseVisualStyleBackColor = True
        ' 
        ' ButtonGrowMask
        ' 
        ButtonGrowMask.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonGrowMask.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonGrowMask.ImageKey = "DbAdd"
        ButtonGrowMask.ImageList = IconsSmall
        ButtonGrowMask.Location = New Point(216, 353)
        ButtonGrowMask.Name = "ButtonGrowMask"
        ButtonGrowMask.Size = New Size(211, 23)
        ButtonGrowMask.TabIndex = 17
        ButtonGrowMask.Text = "Grow mask from adjacent"
        ButtonGrowMask.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonGrowMask, "Expand the current mask to adjacent vertices.")
        ButtonGrowMask.UseVisualStyleBackColor = True
        ' 
        ' GroupBoxZaps
        ' 
        GroupBoxZaps.Controls.Add(CheckBoxInflate)
        GroupBoxZaps.Controls.Add(Label5)
        GroupBoxZaps.Controls.Add(Label4)
        GroupBoxZaps.Controls.Add(Label3)
        GroupBoxZaps.Controls.Add(IncrementalCheck)
        GroupBoxZaps.Controls.Add(Fix_Z)
        GroupBoxZaps.Controls.Add(Fix_Y)
        GroupBoxZaps.Controls.Add(Fix_X)
        GroupBoxZaps.Location = New Point(216, 44)
        GroupBoxZaps.Name = "GroupBoxZaps"
        GroupBoxZaps.Size = New Size(211, 164)
        GroupBoxZaps.TabIndex = 16
        GroupBoxZaps.TabStop = False
        GroupBoxZaps.Text = "Fix values"
        ' 
        ' CheckBoxInflate
        ' 
        CheckBoxInflate.Location = New Point(12, 133)
        CheckBoxInflate.Name = "CheckBoxInflate"
        CheckBoxInflate.Size = New Size(95, 19)
        CheckBoxInflate.TabIndex = 18
        CheckBoxInflate.Text = "Inflate (beta)"
        ToolTip1.SetToolTip(CheckBoxInflate, "Project fix offsets outward from the mesh center. Experimental.")
        CheckBoxInflate.UseVisualStyleBackColor = True
        ' 
        ' Label5
        ' 
        Label5.Location = New Point(12, 77)
        Label5.Name = "Label5"
        Label5.Size = New Size(22, 23)
        Label5.TabIndex = 2
        Label5.Text = "Z"
        Label5.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label4
        ' 
        Label4.Location = New Point(11, 48)
        Label4.Name = "Label4"
        Label4.Size = New Size(22, 23)
        Label4.TabIndex = 0
        Label4.Text = "Y"
        Label4.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label3
        ' 
        Label3.Location = New Point(12, 22)
        Label3.Name = "Label3"
        Label3.Size = New Size(22, 23)
        Label3.TabIndex = 1
        Label3.Text = "X"
        Label3.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' IncrementalCheck
        ' 
        IncrementalCheck.Checked = True
        IncrementalCheck.CheckState = CheckState.Checked
        IncrementalCheck.Location = New Point(12, 108)
        IncrementalCheck.Name = "IncrementalCheck"
        IncrementalCheck.Size = New Size(95, 19)
        IncrementalCheck.TabIndex = 14
        IncrementalCheck.Text = "Incremental"
        ToolTip1.SetToolTip(IncrementalCheck, "Add fix values on top of existing fix data instead of replacing them.")
        IncrementalCheck.UseVisualStyleBackColor = True
        ' 
        ' Fix_Z
        ' 
        Fix_Z.DecimalPlaces = 2
        Fix_Z.Increment = New Decimal(New Integer() {5, 0, 0, 131072})
        Fix_Z.Location = New Point(39, 50)
        Fix_Z.Minimum = New Decimal(New Integer() {100, 0, 0, Integer.MinValue})
        Fix_Z.Name = "Fix_Z"
        Fix_Z.Size = New Size(65, 23)
        Fix_Z.TabIndex = 4
        Fix_Z.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(Fix_Z, "Z offset used when writing fix data.")
        Fix_Z.Value = New Decimal(New Integer() {1, 0, 0, 0})
        ' 
        ' Fix_Y
        ' 
        Fix_Y.DecimalPlaces = 2
        Fix_Y.Increment = New Decimal(New Integer() {5, 0, 0, 131072})
        Fix_Y.Location = New Point(39, 79)
        Fix_Y.Minimum = New Decimal(New Integer() {100, 0, 0, Integer.MinValue})
        Fix_Y.Name = "Fix_Y"
        Fix_Y.Size = New Size(65, 23)
        Fix_Y.TabIndex = 5
        Fix_Y.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(Fix_Y, "Y offset used when writing fix data.")
        Fix_Y.Value = New Decimal(New Integer() {1, 0, 0, 0})
        ' 
        ' Fix_X
        ' 
        Fix_X.DecimalPlaces = 2
        Fix_X.Increment = New Decimal(New Integer() {5, 0, 0, 131072})
        Fix_X.Location = New Point(39, 22)
        Fix_X.Minimum = New Decimal(New Integer() {100, 0, 0, Integer.MinValue})
        Fix_X.Name = "Fix_X"
        Fix_X.Size = New Size(65, 23)
        Fix_X.TabIndex = 3
        Fix_X.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(Fix_X, "X offset used when writing fix data.")
        Fix_X.Value = New Decimal(New Integer() {1, 0, 0, 0})
        ' 
        ' Zap_Fix
        ' 
        Zap_Fix.AutoSize = True
        Zap_Fix.Location = New Point(296, 19)
        Zap_Fix.Name = "Zap_Fix"
        Zap_Fix.Size = New Size(39, 19)
        Zap_Fix.TabIndex = 15
        Zap_Fix.Text = "Fix"
        ToolTip1.SetToolTip(Zap_Fix, "Mark the selected slider as a Wardrobe Manager fix slider.")
        Zap_Fix.UseVisualStyleBackColor = True
        ' 
        ' Zap_Zap
        ' 
        Zap_Zap.AutoSize = True
        Zap_Zap.Checked = True
        Zap_Zap.Location = New Point(224, 19)
        Zap_Zap.Name = "Zap_Zap"
        Zap_Zap.Size = New Size(45, 19)
        Zap_Zap.TabIndex = 14
        Zap_Zap.TabStop = True
        Zap_Zap.Text = "Zap"
        ToolTip1.SetToolTip(Zap_Zap, "Mark the selected slider as a standard zap.")
        Zap_Zap.UseVisualStyleBackColor = True
        ' 
        ' ZapInverted
        ' 
        ZapInverted.AutoSize = True
        ZapInverted.Location = New Point(362, 19)
        ZapInverted.Name = "ZapInverted"
        ZapInverted.Size = New Size(69, 19)
        ZapInverted.TabIndex = 13
        ZapInverted.Text = "Inverted"
        ToolTip1.SetToolTip(ZapInverted, "Invert the selected zap slider.")
        ZapInverted.UseVisualStyleBackColor = True
        ' 
        ' ZapCreate
        ' 
        ZapCreate.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ZapCreate.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ZapCreate.ImageKey = "FileSave"
        ZapCreate.ImageList = IconsSmall
        ZapCreate.Location = New Point(4, 353)
        ZapCreate.Name = "ZapCreate"
        ZapCreate.Size = New Size(206, 23)
        ZapCreate.TabIndex = 12
        ZapCreate.Text = "Create new slider"
        ZapCreate.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ZapCreate, "Create a new zap or fix slider.")
        ZapCreate.UseVisualStyleBackColor = True
        ' 
        ' ZapExclude
        ' 
        ZapExclude.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ZapExclude.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ZapExclude.ImageKey = "EditRemove"
        ZapExclude.ImageList = IconsSmall
        ZapExclude.Location = New Point(216, 320)
        ZapExclude.Name = "ZapExclude"
        ZapExclude.Size = New Size(211, 23)
        ZapExclude.TabIndex = 11
        ZapExclude.Text = "Excludes masked to selected"
        ZapExclude.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ZapExclude, "Remove the currently masked vertices from the selected zap or fix.")
        ZapExclude.UseVisualStyleBackColor = True
        ' 
        ' ZapInclude
        ' 
        ZapInclude.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ZapInclude.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ZapInclude.ImageKey = "EditAdd"
        ZapInclude.ImageList = IconsSmall
        ZapInclude.Location = New Point(216, 291)
        ZapInclude.Name = "ZapInclude"
        ZapInclude.Size = New Size(211, 23)
        ZapInclude.TabIndex = 10
        ZapInclude.Text = "Includes masked to selected"
        ZapInclude.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ZapInclude, "Add the currently masked vertices to the selected zap or fix.")
        ZapInclude.UseVisualStyleBackColor = True
        ' 
        ' ZapLoad
        ' 
        ZapLoad.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ZapLoad.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ZapLoad.ImageKey = "CompFile"
        ZapLoad.ImageList = IconsSmall
        ZapLoad.Location = New Point(216, 228)
        ZapLoad.Name = "ZapLoad"
        ZapLoad.Size = New Size(211, 23)
        ZapLoad.TabIndex = 9
        ZapLoad.Text = "Load Mask from selected"
        ZapLoad.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ZapLoad, "Load the selected zap or fix vertices into the current mask.")
        ZapLoad.UseVisualStyleBackColor = True
        ' 
        ' ListView2
        ' 
        ListView2.Columns.AddRange(New ColumnHeader() {Zap, ColumnHeader2})
        ListView2.FullRowSelect = True
        ListView2.Location = New Point(6, 22)
        ListView2.MultiSelect = False
        ListView2.Name = "ListView2"
        ListView2.Size = New Size(204, 325)
        ListView2.TabIndex = 0
        ToolTip1.SetToolTip(ListView2, "List of zaps and fix sliders for the current project.")
        ListView2.UseCompatibleStateImageBehavior = False
        ListView2.View = View.Details
        ' 
        ' Zap
        ' 
        Zap.Text = "Zap"
        Zap.Width = 120
        ' 
        ' ColumnHeader2
        ' 
        ColumnHeader2.Text = "Type"
        ' 
        ' GroupBox7
        ' 
        GroupBox7.Controls.Add(ButtonClickAll)
        GroupBox7.Controls.Add(ComboBoxAllXYZ)
        GroupBox7.Controls.Add(RadioButton2)
        GroupBox7.Controls.Add(RadioButton1)
        GroupBox7.Controls.Add(ButtonInvertMask)
        GroupBox7.Controls.Add(ButtonUnmaskAll)
        GroupBox7.Controls.Add(ButtonMaskAll)
        GroupBox7.Location = New Point(251, 22)
        GroupBox7.Name = "GroupBox7"
        GroupBox7.Size = New Size(439, 72)
        GroupBox7.TabIndex = 12
        GroupBox7.TabStop = False
        GroupBox7.Text = "Mask"
        ' 
        ' ButtonClickAll
        ' 
        ButtonClickAll.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonClickAll.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonClickAll.ImageKey = "ConnectNo"
        ButtonClickAll.ImageList = IconsSmall
        ButtonClickAll.Location = New Point(246, 43)
        ButtonClickAll.Name = "ButtonClickAll"
        ButtonClickAll.Size = New Size(96, 23)
        ButtonClickAll.TabIndex = 18
        ButtonClickAll.Text = "Click all"
        ButtonClickAll.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonClickAll, "Extend the current mask or unmask operation to all vertices in the selected direction.")
        ButtonClickAll.UseVisualStyleBackColor = True
        ' 
        ' ComboBoxAllXYZ
        ' 
        ComboBoxAllXYZ.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ComboBoxAllXYZ.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBoxAllXYZ.FormattingEnabled = True
        ComboBoxAllXYZ.Items.AddRange(New Object() {"Above", "Below", "Right", "Left", "Front", "Back"})
        ComboBoxAllXYZ.Location = New Point(340, 43)
        ComboBoxAllXYZ.Name = "ComboBoxAllXYZ"
        ComboBoxAllXYZ.Size = New Size(91, 23)
        ComboBoxAllXYZ.TabIndex = 17
        ToolTip1.SetToolTip(ComboBoxAllXYZ, "Select a direction for the Click All mask expansion.")
        ' 
        ' RadioButton2
        ' 
        RadioButton2.AutoSize = True
        RadioButton2.Location = New Point(117, 44)
        RadioButton2.Name = "RadioButton2"
        RadioButton2.Size = New Size(124, 19)
        RadioButton2.TabIndex = 16
        RadioButton2.TabStop = True
        RadioButton2.Text = "Ctrl+Click Unmask"
        ToolTip1.SetToolTip(RadioButton2, "Ctrl+Click in the preview removes vertices from the mask.")
        RadioButton2.UseVisualStyleBackColor = True
        ' 
        ' RadioButton1
        ' 
        RadioButton1.AutoSize = True
        RadioButton1.Checked = True
        RadioButton1.Location = New Point(6, 44)
        RadioButton1.Name = "RadioButton1"
        RadioButton1.Size = New Size(109, 19)
        RadioButton1.TabIndex = 15
        RadioButton1.TabStop = True
        RadioButton1.Text = "Ctrl+Click Mask"
        ToolTip1.SetToolTip(RadioButton1, "Ctrl+Click in the preview adds vertices to the mask.")
        RadioButton1.UseVisualStyleBackColor = True
        ' 
        ' ButtonInvertMask
        ' 
        ButtonInvertMask.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonInvertMask.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonInvertMask.ImageKey = "AgtReload"
        ButtonInvertMask.ImageList = IconsSmall
        ButtonInvertMask.Location = New Point(304, 15)
        ButtonInvertMask.Name = "ButtonInvertMask"
        ButtonInvertMask.Size = New Size(128, 23)
        ButtonInvertMask.TabIndex = 14
        ButtonInvertMask.Text = "Invert mask"
        ButtonInvertMask.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonInvertMask, "Invert the current vertex mask.")
        ButtonInvertMask.UseVisualStyleBackColor = True
        ' 
        ' ButtonUnmaskAll
        ' 
        ButtonUnmaskAll.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonUnmaskAll.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonUnmaskAll.ImageKey = "ConnectCreating"
        ButtonUnmaskAll.ImageList = IconsSmall
        ButtonUnmaskAll.Location = New Point(155, 15)
        ButtonUnmaskAll.Name = "ButtonUnmaskAll"
        ButtonUnmaskAll.Size = New Size(128, 23)
        ButtonUnmaskAll.TabIndex = 13
        ButtonUnmaskAll.Text = "Unmask all"
        ButtonUnmaskAll.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonUnmaskAll, "Clear the current vertex mask.")
        ButtonUnmaskAll.UseVisualStyleBackColor = True
        ' 
        ' ButtonMaskAll
        ' 
        ButtonMaskAll.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonMaskAll.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMaskAll.ImageKey = "ConnectNo"
        ButtonMaskAll.ImageList = IconsSmall
        ButtonMaskAll.Location = New Point(4, 15)
        ButtonMaskAll.Name = "ButtonMaskAll"
        ButtonMaskAll.Size = New Size(130, 23)
        ButtonMaskAll.TabIndex = 11
        ButtonMaskAll.Text = "Mask all"
        ButtonMaskAll.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMaskAll, "Mask all vertices of the current shape.")
        ButtonMaskAll.UseVisualStyleBackColor = True
        ' 
        ' GroupBox4
        ' 
        GroupBox4.Controls.Add(Label2)
        GroupBox4.Controls.Add(NumericUpDown2)
        GroupBox4.Controls.Add(ButtonUnmaskByBones)
        GroupBox4.Controls.Add(ButtonMaskByBones)
        GroupBox4.Controls.Add(Label1)
        GroupBox4.Controls.Add(NumericUpDown1)
        GroupBox4.Location = New Point(251, 100)
        GroupBox4.Name = "GroupBox4"
        GroupBox4.Size = New Size(439, 57)
        GroupBox4.TabIndex = 1
        GroupBox4.TabStop = False
        GroupBox4.Text = "Mask by bones"
        ' 
        ' Label2
        ' 
        Label2.Location = New Point(174, 22)
        Label2.Name = "Label2"
        Label2.Size = New Size(22, 23)
        Label2.TabIndex = 10
        Label2.Text = "to"
        Label2.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' NumericUpDown2
        ' 
        NumericUpDown2.DecimalPlaces = 2
        NumericUpDown2.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        NumericUpDown2.Location = New Point(202, 22)
        NumericUpDown2.Maximum = New Decimal(New Integer() {1, 0, 0, 0})
        NumericUpDown2.Minimum = New Decimal(New Integer() {1, 0, 0, 131072})
        NumericUpDown2.Name = "NumericUpDown2"
        NumericUpDown2.Size = New Size(50, 23)
        NumericUpDown2.TabIndex = 2
        NumericUpDown2.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(NumericUpDown2, "Maximum bone weight threshold.")
        NumericUpDown2.Value = New Decimal(New Integer() {1, 0, 0, 0})
        ' 
        ' ButtonUnmaskByBones
        ' 
        ButtonUnmaskByBones.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonUnmaskByBones.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonUnmaskByBones.ImageKey = "ConnectCreating"
        ButtonUnmaskByBones.ImageList = IconsSmall
        ButtonUnmaskByBones.Location = New Point(350, 22)
        ButtonUnmaskByBones.Name = "ButtonUnmaskByBones"
        ButtonUnmaskByBones.Size = New Size(83, 23)
        ButtonUnmaskByBones.TabIndex = 9
        ButtonUnmaskByBones.Text = "Unmask"
        ButtonUnmaskByBones.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonUnmaskByBones, "Unmask vertices influenced by the selected bones and weight range.")
        ButtonUnmaskByBones.UseVisualStyleBackColor = True
        ' 
        ' ButtonMaskByBones
        ' 
        ButtonMaskByBones.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonMaskByBones.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonMaskByBones.ImageKey = "ConnectNo"
        ButtonMaskByBones.ImageList = IconsSmall
        ButtonMaskByBones.Location = New Point(261, 22)
        ButtonMaskByBones.Name = "ButtonMaskByBones"
        ButtonMaskByBones.Size = New Size(83, 23)
        ButtonMaskByBones.TabIndex = 8
        ButtonMaskByBones.Text = "Mask"
        ButtonMaskByBones.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMaskByBones, "Mask vertices influenced by the selected bones and weight range.")
        ButtonMaskByBones.UseVisualStyleBackColor = True
        ' 
        ' Label1
        ' 
        Label1.Location = New Point(6, 22)
        Label1.Name = "Label1"
        Label1.Size = New Size(105, 23)
        Label1.TabIndex = 3
        Label1.Text = "Weight Threshold"
        Label1.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' NumericUpDown1
        ' 
        NumericUpDown1.DecimalPlaces = 2
        NumericUpDown1.Increment = New Decimal(New Integer() {1, 0, 0, 131072})
        NumericUpDown1.Location = New Point(117, 22)
        NumericUpDown1.Maximum = New Decimal(New Integer() {1, 0, 0, 0})
        NumericUpDown1.Name = "NumericUpDown1"
        NumericUpDown1.Size = New Size(50, 23)
        NumericUpDown1.TabIndex = 0
        NumericUpDown1.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(NumericUpDown1, "Minimum bone weight threshold.")
        ' 
        ' ListView1
        ' 
        ListView1.Columns.AddRange(New ColumnHeader() {Bone, Vertices})
        ListView1.FullRowSelect = True
        ListView1.Location = New Point(6, 22)
        ListView1.Name = "ListView1"
        ListView1.Size = New Size(239, 549)
        ListView1.TabIndex = 0
        ToolTip1.SetToolTip(ListView1, "Select bones to mask vertices by weight range.")
        ListView1.UseCompatibleStateImageBehavior = False
        ListView1.View = View.Details
        ' 
        ' Bone
        ' 
        Bone.Text = "Bone"
        Bone.Width = 150
        ' 
        ' Vertices
        ' 
        Vertices.Text = "Vertices"
        Vertices.TextAlign = HorizontalAlignment.Right
        Vertices.Width = 65
        ' 
        ' TabPage3
        ' 
        TabPage3.BackColor = SystemColors.Control
        TabPage3.Controls.Add(SplitContainer1)
        TabPage3.ImageKey = "RunProg"
        TabPage3.Location = New Point(4, 24)
        TabPage3.Name = "TabPage3"
        TabPage3.Padding = New Padding(3)
        TabPage3.Size = New Size(715, 576)
        TabPage3.TabIndex = 2
        TabPage3.Text = "Sliders presets"
        ' 
        ' SplitContainer1
        ' 
        SplitContainer1.Dock = DockStyle.Fill
        SplitContainer1.FixedPanel = FixedPanel.Panel2
        SplitContainer1.IsSplitterFixed = True
        SplitContainer1.Location = New Point(3, 3)
        SplitContainer1.Name = "SplitContainer1"
        SplitContainer1.Orientation = Orientation.Horizontal
        ' 
        ' SplitContainer1.Panel1
        ' 
        SplitContainer1.Panel1.Controls.Add(Panel2)
        ' 
        ' SplitContainer1.Panel2
        ' 
        SplitContainer1.Panel2.Controls.Add(TableLayoutPanel5)
        SplitContainer1.Size = New Size(709, 570)
        SplitContainer1.SplitterDistance = 512
        SplitContainer1.TabIndex = 0
        ' 
        ' Panel2
        ' 
        Panel2.AutoScroll = True
        Panel2.Controls.Add(TableLayoutPanel4)
        Panel2.Dock = DockStyle.Fill
        Panel2.Location = New Point(0, 0)
        Panel2.Name = "Panel2"
        Panel2.Size = New Size(709, 512)
        Panel2.TabIndex = 1
        ' 
        ' TableLayoutPanel4
        ' 
        TableLayoutPanel4.AutoScroll = True
        TableLayoutPanel4.AutoSize = True
        TableLayoutPanel4.ColumnCount = 3
        TableLayoutPanel4.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.3333321F))
        TableLayoutPanel4.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.3333359F))
        TableLayoutPanel4.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.3333359F))
        TableLayoutPanel4.Dock = DockStyle.Top
        TableLayoutPanel4.Location = New Point(0, 0)
        TableLayoutPanel4.Name = "TableLayoutPanel4"
        TableLayoutPanel4.RowCount = 1
        TableLayoutPanel4.RowStyles.Add(New RowStyle(SizeType.Absolute, 20F))
        TableLayoutPanel4.RowStyles.Add(New RowStyle(SizeType.Absolute, 20F))
        TableLayoutPanel4.Size = New Size(709, 20)
        TableLayoutPanel4.TabIndex = 0
        ' 
        ' TableLayoutPanel5
        ' 
        TableLayoutPanel5.ColumnCount = 4
        TableLayoutPanel5.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel5.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel5.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel5.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel5.Controls.Add(CheckBoxIncGroups, 2, 0)
        TableLayoutPanel5.Controls.Add(CheckBoxIncNIF, 1, 0)
        TableLayoutPanel5.Controls.Add(ButtonCancelPreset, 2, 1)
        TableLayoutPanel5.Controls.Add(ButtonSaveAsPreset, 1, 1)
        TableLayoutPanel5.Controls.Add(ButtonSavePreset, 0, 1)
        TableLayoutPanel5.Controls.Add(CheckBoxIncSlid, 0, 0)
        TableLayoutPanel5.Controls.Add(ButtondelPreset, 3, 1)
        TableLayoutPanel5.Dock = DockStyle.Top
        TableLayoutPanel5.Location = New Point(0, 0)
        TableLayoutPanel5.Name = "TableLayoutPanel5"
        TableLayoutPanel5.RowCount = 2
        TableLayoutPanel5.RowStyles.Add(New RowStyle(SizeType.Absolute, 24F))
        TableLayoutPanel5.RowStyles.Add(New RowStyle(SizeType.Absolute, 31F))
        TableLayoutPanel5.Size = New Size(709, 53)
        TableLayoutPanel5.TabIndex = 14
        ' 
        ' CheckBoxIncGroups
        ' 
        CheckBoxIncGroups.AutoSize = True
        CheckBoxIncGroups.Checked = True
        CheckBoxIncGroups.CheckState = CheckState.Checked
        CheckBoxIncGroups.Dock = DockStyle.Fill
        CheckBoxIncGroups.Location = New Point(357, 3)
        CheckBoxIncGroups.Name = "CheckBoxIncGroups"
        CheckBoxIncGroups.Size = New Size(171, 18)
        CheckBoxIncGroups.TabIndex = 15
        CheckBoxIncGroups.Text = "Include groups"
        ToolTip1.SetToolTip(CheckBoxIncGroups, "Include slider groups when saving a preset.")
        CheckBoxIncGroups.UseVisualStyleBackColor = True
        ' 
        ' CheckBoxIncNIF
        ' 
        CheckBoxIncNIF.AutoSize = True
        CheckBoxIncNIF.Dock = DockStyle.Fill
        CheckBoxIncNIF.Location = New Point(180, 3)
        CheckBoxIncNIF.Name = "CheckBoxIncNIF"
        CheckBoxIncNIF.Size = New Size(171, 18)
        CheckBoxIncNIF.TabIndex = 14
        CheckBoxIncNIF.Text = "Include NIF sliders"
        ToolTip1.SetToolTip(CheckBoxIncNIF, "Include current NIF sliders when saving a preset.")
        CheckBoxIncNIF.UseVisualStyleBackColor = True
        ' 
        ' ButtonCancelPreset
        ' 
        ButtonCancelPreset.Dock = DockStyle.Fill
        ButtonCancelPreset.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonCancelPreset.ImageKey = "AgtActionFail"
        ButtonCancelPreset.ImageList = IconsSmall
        ButtonCancelPreset.Location = New Point(357, 27)
        ButtonCancelPreset.Name = "ButtonCancelPreset"
        ButtonCancelPreset.Size = New Size(171, 25)
        ButtonCancelPreset.TabIndex = 12
        ButtonCancelPreset.Text = "Cancel"
        ButtonCancelPreset.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonCancelPreset, "Discard preview preset changes and reload the selected preset.")
        ButtonCancelPreset.UseVisualStyleBackColor = True
        ' 
        ' ButtonSaveAsPreset
        ' 
        ButtonSaveAsPreset.Dock = DockStyle.Fill
        ButtonSaveAsPreset.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonSaveAsPreset.ImageKey = "FileSaveAs"
        ButtonSaveAsPreset.ImageList = IconsSmall
        ButtonSaveAsPreset.Location = New Point(180, 27)
        ButtonSaveAsPreset.Name = "ButtonSaveAsPreset"
        ButtonSaveAsPreset.Size = New Size(171, 25)
        ButtonSaveAsPreset.TabIndex = 11
        ButtonSaveAsPreset.Text = "Save as..."
        ButtonSaveAsPreset.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonSaveAsPreset, "Save the current slider values as a new preset.")
        ButtonSaveAsPreset.UseVisualStyleBackColor = True
        ' 
        ' ButtonSavePreset
        ' 
        ButtonSavePreset.Dock = DockStyle.Fill
        ButtonSavePreset.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonSavePreset.ImageKey = "FileSave"
        ButtonSavePreset.ImageList = IconsSmall
        ButtonSavePreset.Location = New Point(3, 27)
        ButtonSavePreset.Name = "ButtonSavePreset"
        ButtonSavePreset.Size = New Size(171, 25)
        ButtonSavePreset.TabIndex = 10
        ButtonSavePreset.Text = "Save"
        ButtonSavePreset.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonSavePreset, "Overwrite the selected preset file.")
        ButtonSavePreset.UseVisualStyleBackColor = True
        ' 
        ' CheckBoxIncSlid
        ' 
        CheckBoxIncSlid.AutoSize = True
        CheckBoxIncSlid.Checked = True
        CheckBoxIncSlid.CheckState = CheckState.Checked
        CheckBoxIncSlid.Dock = DockStyle.Fill
        CheckBoxIncSlid.Location = New Point(3, 3)
        CheckBoxIncSlid.Name = "CheckBoxIncSlid"
        CheckBoxIncSlid.Size = New Size(171, 18)
        CheckBoxIncSlid.TabIndex = 13
        CheckBoxIncSlid.Text = "Include preset sliders"
        ToolTip1.SetToolTip(CheckBoxIncSlid, "Include current preset sliders when saving a preset.")
        CheckBoxIncSlid.UseVisualStyleBackColor = True
        ' 
        ' ButtondelPreset
        ' 
        ButtondelPreset.Dock = DockStyle.Fill
        ButtondelPreset.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtondelPreset.ImageKey = "ButtonCancel"
        ButtondelPreset.ImageList = IconsSmall
        ButtondelPreset.Location = New Point(534, 27)
        ButtondelPreset.Name = "ButtondelPreset"
        ButtondelPreset.Size = New Size(172, 25)
        ButtondelPreset.TabIndex = 16
        ButtondelPreset.Text = "Delete"
        ButtondelPreset.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtondelPreset, "Delete the selected preset from its source file.")
        ButtondelPreset.UseVisualStyleBackColor = True
        ' 
        ' TabPage4
        ' 
        TabPage4.BackColor = SystemColors.Control
        TabPage4.Controls.Add(GroupBox9)
        TabPage4.ImageKey = "AgtVirusSafe"
        TabPage4.Location = New Point(4, 24)
        TabPage4.Name = "TabPage4"
        TabPage4.Size = New Size(715, 576)
        TabPage4.TabIndex = 3
        TabPage4.Text = "Posing and baking"
        ' 
        ' GroupBox9
        ' 
        GroupBox9.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox9.Controls.Add(ButtonReloadBonePose)
        GroupBox9.Controls.Add(ButtonClearPoseTransforms)
        GroupBox9.Controls.Add(ButtonClearBoneTransform)
        GroupBox9.Controls.Add(ButtonReloadPose)
        GroupBox9.Controls.Add(TableLayoutPanel6)
        GroupBox9.Controls.Add(GroupBox10)
        GroupBox9.Controls.Add(TreeViewSkeleton)
        GroupBox9.Location = New Point(6, 6)
        GroupBox9.Name = "GroupBox9"
        GroupBox9.Size = New Size(704, 574)
        GroupBox9.TabIndex = 1
        GroupBox9.TabStop = False
        GroupBox9.Text = "Skeleton"
        ' 
        ' ButtonReloadBonePose
        ' 
        ButtonReloadBonePose.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonReloadBonePose.ImageKey = "CompFile"
        ButtonReloadBonePose.ImageList = IconsSmall
        ButtonReloadBonePose.Location = New Point(264, 295)
        ButtonReloadBonePose.Name = "ButtonReloadBonePose"
        ButtonReloadBonePose.Size = New Size(237, 25)
        ButtonReloadBonePose.TabIndex = 23
        ButtonReloadBonePose.Text = "Reload bone transforms"
        ButtonReloadBonePose.TextAlign = ContentAlignment.MiddleLeft
        ButtonReloadBonePose.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonReloadBonePose, "Reload the selected bone transform from the selected saved pose.")
        ButtonReloadBonePose.UseVisualStyleBackColor = True
        ' 
        ' ButtonClearPoseTransforms
        ' 
        ButtonClearPoseTransforms.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonClearPoseTransforms.ImageKey = "AgtActionFail"
        ButtonClearPoseTransforms.ImageList = IconsSmall
        ButtonClearPoseTransforms.Location = New Point(265, 326)
        ButtonClearPoseTransforms.Name = "ButtonClearPoseTransforms"
        ButtonClearPoseTransforms.Size = New Size(236, 25)
        ButtonClearPoseTransforms.TabIndex = 22
        ButtonClearPoseTransforms.Text = "Delete pose transforms"
        ButtonClearPoseTransforms.TextAlign = ContentAlignment.MiddleLeft
        ButtonClearPoseTransforms.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonClearPoseTransforms, "Delete all custom transforms from the working pose.")
        ButtonClearPoseTransforms.UseVisualStyleBackColor = True
        ' 
        ' ButtonClearBoneTransform
        ' 
        ButtonClearBoneTransform.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonClearBoneTransform.ImageKey = "EditRemove"
        ButtonClearBoneTransform.ImageList = IconsSmall
        ButtonClearBoneTransform.Location = New Point(265, 357)
        ButtonClearBoneTransform.Name = "ButtonClearBoneTransform"
        ButtonClearBoneTransform.Size = New Size(236, 25)
        ButtonClearBoneTransform.TabIndex = 21
        ButtonClearBoneTransform.Text = "Clear bone transforms"
        ButtonClearBoneTransform.TextAlign = ContentAlignment.MiddleLeft
        ButtonClearBoneTransform.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonClearBoneTransform, "Clear the custom transform of the selected bone.")
        ButtonClearBoneTransform.UseVisualStyleBackColor = True
        ' 
        ' ButtonReloadPose
        ' 
        ButtonReloadPose.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ButtonReloadPose.ImageKey = "AgtUpdateDrivers"
        ButtonReloadPose.ImageList = IconsSmall
        ButtonReloadPose.Location = New Point(265, 264)
        ButtonReloadPose.Name = "ButtonReloadPose"
        ButtonReloadPose.Size = New Size(237, 25)
        ButtonReloadPose.TabIndex = 19
        ButtonReloadPose.Text = "Reset to selected pose"
        ButtonReloadPose.TextAlign = ContentAlignment.MiddleLeft
        ButtonReloadPose.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonReloadPose, "Reset the working pose to the currently selected saved pose.")
        ButtonReloadPose.UseVisualStyleBackColor = True
        ' 
        ' TableLayoutPanel6
        ' 
        TableLayoutPanel6.ColumnCount = 4
        TableLayoutPanel6.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel6.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel6.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel6.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25F))
        TableLayoutPanel6.Controls.Add(PoseUnBakeShapeButton, 3, 1)
        TableLayoutPanel6.Controls.Add(PoseBakeShapeButton, 2, 1)
        TableLayoutPanel6.Controls.Add(CheckBoxSaveSAF, 3, 0)
        TableLayoutPanel6.Controls.Add(PoseUnBakeButton, 1, 1)
        TableLayoutPanel6.Controls.Add(PoseBakeButton, 0, 1)
        TableLayoutPanel6.Controls.Add(PoseSaveAsButton, 1, 0)
        TableLayoutPanel6.Controls.Add(PoseSaveButton, 0, 0)
        TableLayoutPanel6.Controls.Add(PoseDeleteButton, 2, 0)
        TableLayoutPanel6.Dock = DockStyle.Bottom
        TableLayoutPanel6.Location = New Point(3, 506)
        TableLayoutPanel6.Name = "TableLayoutPanel6"
        TableLayoutPanel6.RowCount = 2
        TableLayoutPanel6.RowStyles.Add(New RowStyle(SizeType.Absolute, 31F))
        TableLayoutPanel6.RowStyles.Add(New RowStyle(SizeType.Absolute, 31F))
        TableLayoutPanel6.RowStyles.Add(New RowStyle(SizeType.Absolute, 20F))
        TableLayoutPanel6.Size = New Size(698, 65)
        TableLayoutPanel6.TabIndex = 15
        ' 
        ' PoseUnBakeShapeButton
        ' 
        PoseUnBakeShapeButton.Dock = DockStyle.Fill
        PoseUnBakeShapeButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseUnBakeShapeButton.ImageKey = "AgtReload"
        PoseUnBakeShapeButton.ImageList = IconsSmall
        PoseUnBakeShapeButton.Location = New Point(525, 34)
        PoseUnBakeShapeButton.Name = "PoseUnBakeShapeButton"
        PoseUnBakeShapeButton.Size = New Size(170, 28)
        PoseUnBakeShapeButton.TabIndex = 26
        PoseUnBakeShapeButton.Text = "Un-Bake in shape"
        PoseUnBakeShapeButton.TextAlign = ContentAlignment.MiddleLeft
        PoseUnBakeShapeButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseUnBakeShapeButton, "Invert a previously baked pose only on the selected shape.")
        PoseUnBakeShapeButton.UseVisualStyleBackColor = True
        ' 
        ' PoseBakeShapeButton
        ' 
        PoseBakeShapeButton.Dock = DockStyle.Fill
        PoseBakeShapeButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseBakeShapeButton.ImageKey = "AgtVirusSafe"
        PoseBakeShapeButton.ImageList = IconsSmall
        PoseBakeShapeButton.Location = New Point(351, 34)
        PoseBakeShapeButton.Name = "PoseBakeShapeButton"
        PoseBakeShapeButton.Size = New Size(168, 28)
        PoseBakeShapeButton.TabIndex = 25
        PoseBakeShapeButton.Text = "Bake in shape"
        PoseBakeShapeButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseBakeShapeButton, "Bake the current pose only into the selected shape.")
        PoseBakeShapeButton.UseVisualStyleBackColor = True
        ' 
        ' CheckBoxSaveSAF
        ' 
        CheckBoxSaveSAF.AutoSize = True
        CheckBoxSaveSAF.Checked = True
        CheckBoxSaveSAF.CheckState = CheckState.Checked
        CheckBoxSaveSAF.Dock = DockStyle.Fill
        CheckBoxSaveSAF.Location = New Point(525, 3)
        CheckBoxSaveSAF.Name = "CheckBoxSaveSAF"
        CheckBoxSaveSAF.Size = New Size(170, 25)
        CheckBoxSaveSAF.TabIndex = 24
        CheckBoxSaveSAF.Text = "Save for screen archer also"
        ToolTip1.SetToolTip(CheckBoxSaveSAF, "Also export the pose for Screen Archer / SAM-compatible output.")
        CheckBoxSaveSAF.UseVisualStyleBackColor = True
        ' 
        ' PoseUnBakeButton
        ' 
        PoseUnBakeButton.Dock = DockStyle.Fill
        PoseUnBakeButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseUnBakeButton.ImageKey = "AgtReload"
        PoseUnBakeButton.ImageList = IconsSmall
        PoseUnBakeButton.Location = New Point(177, 34)
        PoseUnBakeButton.Name = "PoseUnBakeButton"
        PoseUnBakeButton.Size = New Size(168, 28)
        PoseUnBakeButton.TabIndex = 23
        PoseUnBakeButton.Text = "Un-Bake in mesh"
        PoseUnBakeButton.TextAlign = ContentAlignment.MiddleLeft
        PoseUnBakeButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseUnBakeButton, "Invert a previously baked pose on the full mesh.")
        PoseUnBakeButton.UseVisualStyleBackColor = True
        ' 
        ' PoseBakeButton
        ' 
        PoseBakeButton.Dock = DockStyle.Fill
        PoseBakeButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseBakeButton.ImageKey = "AgtVirusSafe"
        PoseBakeButton.ImageList = IconsSmall
        PoseBakeButton.Location = New Point(3, 34)
        PoseBakeButton.Name = "PoseBakeButton"
        PoseBakeButton.Size = New Size(168, 28)
        PoseBakeButton.TabIndex = 12
        PoseBakeButton.Text = "Bake in mesh"
        PoseBakeButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseBakeButton, "Bake the current pose into all mesh vertex positions.")
        PoseBakeButton.UseVisualStyleBackColor = True
        ' 
        ' PoseSaveAsButton
        ' 
        PoseSaveAsButton.Dock = DockStyle.Fill
        PoseSaveAsButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseSaveAsButton.ImageKey = "FileSaveAs"
        PoseSaveAsButton.ImageList = IconsSmall
        PoseSaveAsButton.Location = New Point(177, 3)
        PoseSaveAsButton.Name = "PoseSaveAsButton"
        PoseSaveAsButton.Size = New Size(168, 25)
        PoseSaveAsButton.TabIndex = 11
        PoseSaveAsButton.Text = "Save as..."
        PoseSaveAsButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseSaveAsButton, "Save the current pose as a new pose.")
        PoseSaveAsButton.UseVisualStyleBackColor = True
        ' 
        ' PoseSaveButton
        ' 
        PoseSaveButton.Dock = DockStyle.Fill
        PoseSaveButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseSaveButton.ImageKey = "FileSave"
        PoseSaveButton.ImageList = IconsSmall
        PoseSaveButton.Location = New Point(3, 3)
        PoseSaveButton.Name = "PoseSaveButton"
        PoseSaveButton.Size = New Size(168, 25)
        PoseSaveButton.TabIndex = 10
        PoseSaveButton.Text = "Save"
        PoseSaveButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseSaveButton, "Save the current pose over the selected pose entry.")
        PoseSaveButton.UseVisualStyleBackColor = True
        ' 
        ' PoseDeleteButton
        ' 
        PoseDeleteButton.Dock = DockStyle.Fill
        PoseDeleteButton.Font = New Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        PoseDeleteButton.ImageKey = "ButtonCancel"
        PoseDeleteButton.ImageList = IconsSmall
        PoseDeleteButton.Location = New Point(351, 3)
        PoseDeleteButton.Name = "PoseDeleteButton"
        PoseDeleteButton.Size = New Size(168, 25)
        PoseDeleteButton.TabIndex = 16
        PoseDeleteButton.Text = "Delete"
        PoseDeleteButton.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(PoseDeleteButton, "Delete the selected pose from its source file.")
        PoseDeleteButton.UseVisualStyleBackColor = True
        ' 
        ' GroupBox10
        ' 
        GroupBox10.Controls.Add(TrackBar8)
        GroupBox10.Controls.Add(TrackBar7)
        GroupBox10.Controls.Add(TrackBar6)
        GroupBox10.Controls.Add(TrackBar5)
        GroupBox10.Controls.Add(TrackBar4)
        GroupBox10.Controls.Add(TrackBar3)
        GroupBox10.Controls.Add(TrackBar2)
        GroupBox10.Controls.Add(Label25)
        GroupBox10.Controls.Add(Label24)
        GroupBox10.Controls.Add(Label23)
        GroupBox10.Controls.Add(Label22)
        GroupBox10.Controls.Add(Label21)
        GroupBox10.Controls.Add(Label20)
        GroupBox10.Controls.Add(Label19)
        GroupBox10.Location = New Point(265, 22)
        GroupBox10.Name = "GroupBox10"
        GroupBox10.Size = New Size(425, 236)
        GroupBox10.TabIndex = 1
        GroupBox10.TabStop = False
        GroupBox10.Text = "Posing"
        ' 
        ' TrackBar8
        ' 
        TrackBar8.AccentColor = SystemColors.HotTrack
        TrackBar8.BackColor = SystemColors.Control
        TrackBar8.LargeChange = 0.5R
        TrackBar8.Location = New Point(104, 201)
        TrackBar8.Maximum = 10R
        TrackBar8.Minimum = 0.1R
        TrackBar8.MinimumSize = New Size(100, 24)
        TrackBar8.Name = "TrackBar8"
        TrackBar8.Size = New Size(305, 28)
        TrackBar8.SmallChange = 0.05R
        TrackBar8.TabIndex = 13
        TrackBar8.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar8.ThumbColor = SystemColors.HotTrack
        TrackBar8.ThumbRadius = 4F
        TrackBar8.TickFrequency = 1R
        ToolTip1.SetToolTip(TrackBar8, "Adjust scale for the selected bone.")
        TrackBar8.TrackColor = SystemColors.ControlDark
        TrackBar8.Value = 1R
        ' 
        ' TrackBar7
        ' 
        TrackBar7.AccentColor = SystemColors.HotTrack
        TrackBar7.BackColor = SystemColors.Control
        TrackBar7.DisplayFormat = "0.00°"
        TrackBar7.FillMode = TinySliderFillMode.Center
        TrackBar7.LargeChange = 5R
        TrackBar7.Location = New Point(104, 171)
        TrackBar7.Maximum = 180R
        TrackBar7.Minimum = -180R
        TrackBar7.MinimumSize = New Size(100, 24)
        TrackBar7.Name = "TrackBar7"
        TrackBar7.Size = New Size(305, 28)
        TrackBar7.SmallChange = 0.5R
        TrackBar7.TabIndex = 12
        TrackBar7.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar7.ThumbColor = SystemColors.HotTrack
        TrackBar7.ThumbRadius = 4F
        TrackBar7.TickFrequency = 30R
        ToolTip1.SetToolTip(TrackBar7, "Adjust rotation Z for the selected bone.")
        TrackBar7.TrackColor = SystemColors.ControlDark
        ' 
        ' TrackBar6
        ' 
        TrackBar6.AccentColor = SystemColors.HotTrack
        TrackBar6.BackColor = SystemColors.Control
        TrackBar6.DisplayFormat = "0.00°"
        TrackBar6.FillMode = TinySliderFillMode.Center
        TrackBar6.LargeChange = 5R
        TrackBar6.Location = New Point(104, 141)
        TrackBar6.Maximum = 180R
        TrackBar6.Minimum = -180R
        TrackBar6.MinimumSize = New Size(100, 24)
        TrackBar6.Name = "TrackBar6"
        TrackBar6.Size = New Size(305, 28)
        TrackBar6.SmallChange = 0.5R
        TrackBar6.TabIndex = 11
        TrackBar6.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar6.ThumbColor = SystemColors.HotTrack
        TrackBar6.ThumbRadius = 4F
        TrackBar6.TickFrequency = 30R
        ToolTip1.SetToolTip(TrackBar6, "Adjust rotation Y for the selected bone.")
        TrackBar6.TrackColor = SystemColors.ControlDark
        ' 
        ' TrackBar5
        ' 
        TrackBar5.AccentColor = SystemColors.HotTrack
        TrackBar5.BackColor = SystemColors.Control
        TrackBar5.DisplayFormat = "0.00°"
        TrackBar5.FillMode = TinySliderFillMode.Center
        TrackBar5.LargeChange = 5R
        TrackBar5.Location = New Point(104, 111)
        TrackBar5.Maximum = 180R
        TrackBar5.Minimum = -180R
        TrackBar5.MinimumSize = New Size(100, 24)
        TrackBar5.Name = "TrackBar5"
        TrackBar5.Size = New Size(305, 28)
        TrackBar5.SmallChange = 0.5R
        TrackBar5.TabIndex = 10
        TrackBar5.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar5.ThumbColor = SystemColors.HotTrack
        TrackBar5.ThumbRadius = 4F
        TrackBar5.TickFrequency = 30R
        ToolTip1.SetToolTip(TrackBar5, "Adjust rotation X for the selected bone.")
        TrackBar5.TrackColor = SystemColors.ControlDark
        ' 
        ' TrackBar4
        ' 
        TrackBar4.AccentColor = SystemColors.HotTrack
        TrackBar4.BackColor = SystemColors.Control
        TrackBar4.FillMode = TinySliderFillMode.Center
        TrackBar4.LargeChange = 5R
        TrackBar4.Location = New Point(104, 81)
        TrackBar4.Minimum = -100R
        TrackBar4.MinimumSize = New Size(100, 24)
        TrackBar4.Name = "TrackBar4"
        TrackBar4.Size = New Size(305, 28)
        TrackBar4.SmallChange = 0.5R
        TrackBar4.TabIndex = 9
        TrackBar4.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar4.ThumbColor = SystemColors.HotTrack
        TrackBar4.ThumbRadius = 4F
        ToolTip1.SetToolTip(TrackBar4, "Adjust translation Z for the selected bone.")
        TrackBar4.TrackColor = SystemColors.ControlDark
        ' 
        ' TrackBar3
        ' 
        TrackBar3.AccentColor = SystemColors.HotTrack
        TrackBar3.BackColor = SystemColors.Control
        TrackBar3.FillMode = TinySliderFillMode.Center
        TrackBar3.LargeChange = 5R
        TrackBar3.Location = New Point(104, 51)
        TrackBar3.Minimum = -100R
        TrackBar3.MinimumSize = New Size(100, 24)
        TrackBar3.Name = "TrackBar3"
        TrackBar3.Size = New Size(305, 28)
        TrackBar3.SmallChange = 0.5R
        TrackBar3.TabIndex = 8
        TrackBar3.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar3.ThumbColor = SystemColors.HotTrack
        TrackBar3.ThumbRadius = 4F
        ToolTip1.SetToolTip(TrackBar3, "Adjust translation Y for the selected bone.")
        TrackBar3.TrackColor = SystemColors.ControlDark
        ' 
        ' TrackBar2
        ' 
        TrackBar2.AccentColor = SystemColors.HotTrack
        TrackBar2.BackColor = SystemColors.Control
        TrackBar2.FillMode = TinySliderFillMode.Center
        TrackBar2.LargeChange = 5R
        TrackBar2.Location = New Point(104, 21)
        TrackBar2.Minimum = -100R
        TrackBar2.MinimumSize = New Size(100, 24)
        TrackBar2.Name = "TrackBar2"
        TrackBar2.Size = New Size(305, 28)
        TrackBar2.SmallChange = 0.5R
        TrackBar2.TabIndex = 7
        TrackBar2.TextBoxTextAlign = HorizontalAlignment.Right
        TrackBar2.ThumbColor = SystemColors.HotTrack
        TrackBar2.ThumbRadius = 4F
        ToolTip1.SetToolTip(TrackBar2, "Adjust translation X for the selected bone.")
        TrackBar2.TrackColor = SystemColors.ControlDark
        ' 
        ' Label25
        ' 
        Label25.Location = New Point(6, 204)
        Label25.Name = "Label25"
        Label25.Size = New Size(93, 21)
        Label25.TabIndex = 6
        Label25.Text = "Scale"
        Label25.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label24
        ' 
        Label24.Location = New Point(6, 174)
        Label24.Name = "Label24"
        Label24.Size = New Size(93, 21)
        Label24.TabIndex = 5
        Label24.Text = "Rotation Z"
        Label24.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label23
        ' 
        Label23.Location = New Point(6, 144)
        Label23.Name = "Label23"
        Label23.Size = New Size(93, 21)
        Label23.TabIndex = 4
        Label23.Text = "Rotation Y"
        Label23.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label22
        ' 
        Label22.Location = New Point(6, 114)
        Label22.Name = "Label22"
        Label22.Size = New Size(93, 21)
        Label22.TabIndex = 3
        Label22.Text = "Rotation X"
        Label22.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label21
        ' 
        Label21.Location = New Point(6, 84)
        Label21.Name = "Label21"
        Label21.Size = New Size(93, 21)
        Label21.TabIndex = 2
        Label21.Text = "Translation Z"
        Label21.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label20
        ' 
        Label20.Location = New Point(6, 54)
        Label20.Name = "Label20"
        Label20.Size = New Size(93, 21)
        Label20.TabIndex = 1
        Label20.Text = "Translation Y"
        Label20.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' Label19
        ' 
        Label19.Location = New Point(6, 24)
        Label19.Name = "Label19"
        Label19.Size = New Size(93, 21)
        Label19.TabIndex = 0
        Label19.Text = "Translation X"
        Label19.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' TreeViewSkeleton
        ' 
        TreeViewSkeleton.HideSelection = False
        TreeViewSkeleton.Location = New Point(4, 22)
        TreeViewSkeleton.Name = "TreeViewSkeleton"
        TreeViewSkeleton.Size = New Size(255, 481)
        TreeViewSkeleton.TabIndex = 0
        ToolTip1.SetToolTip(TreeViewSkeleton, "Browse skeleton bones for pose editing.")
        ' 
        ' TabPage5
        ' 
        TabPage5.BackColor = SystemColors.Control
        TabPage5.Controls.Add(btnMakeHelper)
        TabPage5.Controls.Add(btnConvertToRenderable)
        TabPage5.Controls.Add(ButtonMaskOccluded)
        TabPage5.Controls.Add(ButtonConform)
        TabPage5.Controls.Add(ButtonSplitShape)
        TabPage5.Controls.Add(ButtonMergeShapes)
        TabPage5.Controls.Add(btnConvertShader)
        TabPage5.Controls.Add(LabelConvertShaderMotivo)
        TabPage5.Controls.Add(ButtonCloneShape)
        TabPage5.ImageKey = "ApplicationsDevelopment"
        TabPage5.Location = New Point(4, 24)
        TabPage5.Name = "TabPage5"
        TabPage5.Size = New Size(715, 576)
        TabPage5.TabIndex = 4
        TabPage5.Text = "Tools"
        ' 
        ' btnMakeHelper
        ' 
        btnMakeHelper.ImageKey = "LayerVisibleOff"
        btnMakeHelper.ImageList = IconsSmall
        btnMakeHelper.Location = New Point(14, 184)
        btnMakeHelper.Name = "btnMakeHelper"
        btnMakeHelper.Size = New Size(260, 26)
        btnMakeHelper.TabIndex = 5
        btnMakeHelper.Text = "Make shape hidden"
        btnMakeHelper.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(btnMakeHelper, resources.GetString("btnMakeHelper.ToolTip"))
        btnMakeHelper.UseVisualStyleBackColor = True
        ' 
        ' btnConvertToRenderable
        ' 
        btnConvertToRenderable.ImageKey = "LayerVisibleOn"
        btnConvertToRenderable.ImageList = IconsSmall
        btnConvertToRenderable.Location = New Point(14, 150)
        btnConvertToRenderable.Name = "btnConvertToRenderable"
        btnConvertToRenderable.Size = New Size(260, 26)
        btnConvertToRenderable.TabIndex = 4
        btnConvertToRenderable.Text = "Make shape renderable"
        btnConvertToRenderable.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(btnConvertToRenderable, resources.GetString("btnConvertToRenderable.ToolTip"))
        btnConvertToRenderable.UseVisualStyleBackColor = True
        ' 
        ' ButtonMaskOccluded
        ' 
        ButtonMaskOccluded.ImageKey = "Filter"
        ButtonMaskOccluded.ImageList = IconsSmall
        ButtonMaskOccluded.Location = New Point(14, 14)
        ButtonMaskOccluded.Name = "ButtonMaskOccluded"
        ButtonMaskOccluded.Size = New Size(260, 26)
        ButtonMaskOccluded.TabIndex = 0
        ButtonMaskOccluded.Text = "Layers and Occlusion..."
        ButtonMaskOccluded.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMaskOccluded, "Put the garments in order: what pokes through a garment above moves under it, and what nobody can see is removed or marked, on the garments you choose.")
        ButtonMaskOccluded.UseVisualStyleBackColor = True
        ' 
        ' ButtonConform
        ' 
        ButtonConform.ImageKey = "TabDuplicate"
        ButtonConform.ImageList = IconsSmall
        ButtonConform.Location = New Point(14, 48)
        ButtonConform.Name = "ButtonConform"
        ButtonConform.Size = New Size(260, 26)
        ButtonConform.TabIndex = 1
        ButtonConform.Text = "Conform Sliders..."
        ButtonConform.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonConform, "Project slider morphs from a source shape onto the selected shape using closest-surface projection.")
        ButtonConform.UseVisualStyleBackColor = True
        ' 
        ' ButtonSplitShape
        ' 
        ButtonSplitShape.ImageKey = "EditCut"
        ButtonSplitShape.ImageList = IconsSmall
        ButtonSplitShape.Location = New Point(14, 82)
        ButtonSplitShape.Name = "ButtonSplitShape"
        ButtonSplitShape.Size = New Size(260, 26)
        ButtonSplitShape.TabIndex = 2
        ButtonSplitShape.Text = "Split Shape by Mask"
        ButtonSplitShape.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonSplitShape, "Split the selected shape into two: original keeps un-masked vertices; new shape (_Split) gets masked vertices. OSD morphs are remapped.")
        ButtonSplitShape.UseVisualStyleBackColor = True
        ' 
        ' ButtonMergeShapes
        ' 
        ButtonMergeShapes.ImageKey = "EditCopy"
        ButtonMergeShapes.ImageList = IconsSmall
        ButtonMergeShapes.Location = New Point(14, 116)
        ButtonMergeShapes.Name = "ButtonMergeShapes"
        ButtonMergeShapes.Size = New Size(260, 26)
        ButtonMergeShapes.TabIndex = 3
        ButtonMergeShapes.Text = "Merge Shapes..."
        ButtonMergeShapes.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonMergeShapes, "Merge the selected shape with one or more other shapes. The target shape defines the name and shader. OSD morphs are combined.")
        ButtonMergeShapes.UseVisualStyleBackColor = True
        ' 
        ' btnConvertShader
        ' 
        btnConvertShader.ImageKey = "Appearance"
        btnConvertShader.ImageList = IconsSmall
        btnConvertShader.Location = New Point(14, 218)
        btnConvertShader.Name = "btnConvertShader"
        btnConvertShader.Size = New Size(260, 26)
        btnConvertShader.TabIndex = 6
        btnConvertShader.Text = "Convert shader family"
        btnConvertShader.TextImageRelation = TextImageRelation.ImageBeforeText
        btnConvertShader.UseVisualStyleBackColor = True
        ' 
        ' LabelConvertShaderMotivo
        ' 
        LabelConvertShaderMotivo.ForeColor = SystemColors.GrayText
        LabelConvertShaderMotivo.Location = New Point(280, 218)
        LabelConvertShaderMotivo.Name = "LabelConvertShaderMotivo"
        LabelConvertShaderMotivo.Size = New Size(420, 60)
        LabelConvertShaderMotivo.TabIndex = 7
        ' 
        ' ButtonCloneShape
        ' 
        ButtonCloneShape.ImageKey = "AddGroup"
        ButtonCloneShape.ImageList = IconsSmall
        ButtonCloneShape.Location = New Point(14, 252)
        ButtonCloneShape.Name = "ButtonCloneShape"
        ButtonCloneShape.Size = New Size(260, 26)
        ButtonCloneShape.TabIndex = 8
        ButtonCloneShape.Text = "Clone Shape..."
        ButtonCloneShape.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonCloneShape, "Duplicate the selected shape with its own material, its morphs for every slider and its animation in this NIF's sequences. Physics is not copied.")
        ButtonCloneShape.UseVisualStyleBackColor = True
        ' 
        ' SingleBoneCheck
        ' 
        SingleBoneCheck.AutoSize = True
        SingleBoneCheck.Location = New Point(7, 20)
        SingleBoneCheck.Name = "SingleBoneCheck"
        SingleBoneCheck.Size = New Size(136, 19)
        SingleBoneCheck.TabIndex = 41
        SingleBoneCheck.Text = "Single bone skinning"
        ToolTip1.SetToolTip(SingleBoneCheck, "Use single-bone skinning in preview. Faster, more resilient to complex physics, but posing support is not compatible.")
        SingleBoneCheck.UseVisualStyleBackColor = True
        ' 
        ' NumericMaskRadius
        ' 
        NumericMaskRadius.Location = New Point(446, 16)
        NumericMaskRadius.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        NumericMaskRadius.Name = "NumericMaskRadius"
        NumericMaskRadius.Size = New Size(69, 23)
        NumericMaskRadius.TabIndex = 7
        NumericMaskRadius.TextAlign = HorizontalAlignment.Right
        ToolTip1.SetToolTip(NumericMaskRadius, "Brush radius used for Ctrl+Click masking in the preview.")
        NumericMaskRadius.Value = New Decimal(New Integer() {1, 0, 0, 0})
        ' 
        ' Label17
        ' 
        Label17.Location = New Point(352, 16)
        Label17.Name = "Label17"
        Label17.Size = New Size(88, 23)
        Label17.TabIndex = 44
        Label17.Text = "Mask Radius"
        Label17.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' RecalculateNormalsCheck
        ' 
        RecalculateNormalsCheck.AutoSize = True
        RecalculateNormalsCheck.Location = New Point(180, 20)
        RecalculateNormalsCheck.Name = "RecalculateNormalsCheck"
        RecalculateNormalsCheck.Size = New Size(132, 19)
        RecalculateNormalsCheck.TabIndex = 45
        RecalculateNormalsCheck.Text = "Recalculate normals"
        ToolTip1.SetToolTip(RecalculateNormalsCheck, "Recalculate vertex NORMALS when a slider moves geometry, in both preview and build. Tangents are always recalculated. Shapes whose author locked their normals are left untouched unless ""Ignore authored restrictions"" is on.")
        RecalculateNormalsCheck.UseVisualStyleBackColor = True
        ' 
        ' Label15
        ' 
        Label15.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        Label15.Location = New Point(8, 49)
        Label15.Name = "Label15"
        Label15.Size = New Size(135, 29)
        Label15.TabIndex = 47
        Label15.Text = "Pose"
        Label15.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' ComboBoxPoses
        ' 
        ComboBoxPoses.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        ComboBoxPoses.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBoxPoses.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ComboBoxPoses.FormattingEnabled = True
        ComboBoxPoses.Location = New Point(145, 49)
        ComboBoxPoses.Name = "ComboBoxPoses"
        ComboBoxPoses.Size = New Size(622, 29)
        ComboBoxPoses.TabIndex = 46
        ToolTip1.SetToolTip(ComboBoxPoses, "Select the active pose.")
        ' 
        ' GroupBox11
        ' 
        GroupBox11.Controls.Add(CheckBoxRenderFloor)
        GroupBox11.Controls.Add(Button9)
        GroupBox11.Controls.Add(SingleBoneCheck)
        GroupBox11.Controls.Add(RecalculateNormalsCheck)
        GroupBox11.Controls.Add(NumericMaskRadius)
        GroupBox11.Controls.Add(Label17)
        GroupBox11.Location = New Point(741, 893)
        GroupBox11.Name = "GroupBox11"
        GroupBox11.Size = New Size(877, 45)
        GroupBox11.TabIndex = 48
        GroupBox11.TabStop = False
        GroupBox11.Text = "Redering and masking"
        ' 
        ' CheckBoxRenderFloor
        ' 
        CheckBoxRenderFloor.AutoSize = True
        CheckBoxRenderFloor.Location = New Point(576, 19)
        CheckBoxRenderFloor.Name = "CheckBoxRenderFloor"
        CheckBoxRenderFloor.Size = New Size(91, 19)
        CheckBoxRenderFloor.TabIndex = 47
        CheckBoxRenderFloor.Text = "Render floor"
        ToolTip1.SetToolTip(CheckBoxRenderFloor, "Show the reference floor plane in the preview. Does not affect the built mesh.")
        CheckBoxRenderFloor.UseVisualStyleBackColor = True
        ' 
        ' Button9
        ' 
        Button9.Location = New Point(718, 16)
        Button9.Name = "Button9"
        Button9.Size = New Size(153, 24)
        Button9.TabIndex = 46
        Button9.Text = "Reset camera"
        ToolTip1.SetToolTip(Button9, "Reset the preview camera.")
        Button9.UseVisualStyleBackColor = True
        ' 
        ' GroupBox12
        ' 
        GroupBox12.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox12.Controls.Add(Label28)
        GroupBox12.Controls.Add(TextBox2)
        GroupBox12.Location = New Point(733, -2)
        GroupBox12.Name = "GroupBox12"
        GroupBox12.Size = New Size(885, 50)
        GroupBox12.TabIndex = 49
        GroupBox12.TabStop = False
        ' 
        ' Label28
        ' 
        Label28.Location = New Point(6, 19)
        Label28.Name = "Label28"
        Label28.Size = New Size(124, 23)
        Label28.TabIndex = 1
        Label28.Text = "Description"
        Label28.TextAlign = ContentAlignment.MiddleLeft
        ' 
        ' TextBox2
        ' 
        TextBox2.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        TextBox2.Location = New Point(136, 19)
        TextBox2.Name = "TextBox2"
        TextBox2.Size = New Size(735, 23)
        TextBox2.TabIndex = 0
        ToolTip1.SetToolTip(TextBox2, "Edit the project description.")
        ' 
        ' GroupBox13
        ' 
        GroupBox13.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
        GroupBox13.Controls.Add(ButtonRenderScreenshot)
        GroupBox13.Controls.Add(ComboBoxSize)
        GroupBox13.Controls.Add(Panel1)
        GroupBox13.Controls.Add(ComboBoxPoses)
        GroupBox13.Controls.Add(ComboBoxPresets)
        GroupBox13.Controls.Add(Label15)
        GroupBox13.Controls.Add(Label7)
        GroupBox13.Location = New Point(733, 51)
        GroupBox13.Name = "GroupBox13"
        GroupBox13.Size = New Size(885, 824)
        GroupBox13.TabIndex = 50
        GroupBox13.TabStop = False
        GroupBox13.Text = "Render"
        ' 
        ' ButtonRenderScreenshot
        ' 
        ButtonRenderScreenshot.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ButtonRenderScreenshot.ImageAlign = ContentAlignment.MiddleLeft
        ButtonRenderScreenshot.ImageKey = "AgtUpdateDrivers"
        ButtonRenderScreenshot.ImageList = IconsSmall
        ButtonRenderScreenshot.Location = New Point(773, 49)
        ButtonRenderScreenshot.Name = "ButtonRenderScreenshot"
        ButtonRenderScreenshot.Size = New Size(98, 29)
        ButtonRenderScreenshot.TabIndex = 49
        ButtonRenderScreenshot.Text = "Screenshot"
        ButtonRenderScreenshot.TextImageRelation = TextImageRelation.ImageBeforeText
        ToolTip1.SetToolTip(ButtonRenderScreenshot, "Save a PNG screenshot of the current render preview.")
        ButtonRenderScreenshot.UseVisualStyleBackColor = True
        ' 
        ' ComboBoxSize
        ' 
        ComboBoxSize.Anchor = AnchorStyles.Top Or AnchorStyles.Right
        ComboBoxSize.DropDownStyle = ComboBoxStyle.DropDownList
        ComboBoxSize.Font = New Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, CByte(0))
        ComboBoxSize.FormattingEnabled = True
        ComboBoxSize.Items.AddRange(New Object() {"Default", "Big", "Small"})
        ComboBoxSize.Location = New Point(773, 14)
        ComboBoxSize.Name = "ComboBoxSize"
        ComboBoxSize.Size = New Size(98, 29)
        ComboBoxSize.TabIndex = 48
        ToolTip1.SetToolTip(ComboBoxSize, "Select the body size variant used for preview and build operations. (SkyrimSSE Big and Small support)")
        ' 
        ' Editor_Form
        ' 
        AutoScaleDimensions = New SizeF(7F, 15F)
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(1618, 940)
        Controls.Add(GroupBox13)
        Controls.Add(GroupBox12)
        Controls.Add(GroupBox11)
        Controls.Add(GroupBox6)
        Controls.Add(TabControl1)
        Controls.Add(GroupBox2)
        Controls.Add(GroupBox5)
        DoubleBuffered = True
        FormBorderStyle = FormBorderStyle.FixedToolWindow
        MaximizeBox = False
        MinimizeBox = False
        Name = "Editor_Form"
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        Text = "Selected Target Edition"
        GroupBox6.ResumeLayout(False)
        TableLayoutPanel1.ResumeLayout(False)
        TableLayoutPanel1.PerformLayout()
        CType(GrayScaleTrackbar1, ComponentModel.ISupportInitialize).EndInit()
        GroupBox5.ResumeLayout(False)
        GroupBox5.PerformLayout()
        CType(HHNumericUpDown, ComponentModel.ISupportInitialize).EndInit()
        GroupBox1.ResumeLayout(False)
        GroupBox1.PerformLayout()
        TableLayoutPanel3.ResumeLayout(False)
        GroupBox2.ResumeLayout(False)
        TableLayoutPanel2.ResumeLayout(False)
        TabControl1.ResumeLayout(False)
        TabPage1.ResumeLayout(False)
        TabPage2.ResumeLayout(False)
        GroupBox3.ResumeLayout(False)
        GroupBox8.ResumeLayout(False)
        GroupBox8.PerformLayout()
        GroupBoxZaps.ResumeLayout(False)
        CType(Fix_Z, ComponentModel.ISupportInitialize).EndInit()
        CType(Fix_Y, ComponentModel.ISupportInitialize).EndInit()
        CType(Fix_X, ComponentModel.ISupportInitialize).EndInit()
        GroupBox7.ResumeLayout(False)
        GroupBox7.PerformLayout()
        GroupBox4.ResumeLayout(False)
        CType(NumericUpDown2, ComponentModel.ISupportInitialize).EndInit()
        CType(NumericUpDown1, ComponentModel.ISupportInitialize).EndInit()
        TabPage3.ResumeLayout(False)
        SplitContainer1.Panel1.ResumeLayout(False)
        SplitContainer1.Panel2.ResumeLayout(False)
        CType(SplitContainer1, ComponentModel.ISupportInitialize).EndInit()
        SplitContainer1.ResumeLayout(False)
        Panel2.ResumeLayout(False)
        Panel2.PerformLayout()
        TableLayoutPanel5.ResumeLayout(False)
        TableLayoutPanel5.PerformLayout()
        TabPage4.ResumeLayout(False)
        GroupBox9.ResumeLayout(False)
        TableLayoutPanel6.ResumeLayout(False)
        TableLayoutPanel6.PerformLayout()
        GroupBox10.ResumeLayout(False)
        TabPage5.ResumeLayout(False)
        CType(NumericMaskRadius, ComponentModel.ISupportInitialize).EndInit()
        GroupBox11.ResumeLayout(False)
        GroupBox11.PerformLayout()
        GroupBox12.ResumeLayout(False)
        GroupBox12.PerformLayout()
        GroupBox13.ResumeLayout(False)
        ResumeLayout(False)
    End Sub

    Friend WithEvents GroupBox6 As GroupBox
    Friend WithEvents GrayScaleTrackbar1 As GrayScaleTrackbar
    Friend WithEvents Label14 As Label
    Friend WithEvents CheckBox2 As CheckBox
    Friend WithEvents PropertyGrid1 As PropertyGrid
    Friend WithEvents Label13 As Label
    Friend WithEvents MaterialPathTextbox As TextBox
    Friend WithEvents ComboBoxMaterials As ComboBox
    Friend WithEvents Label12 As Label
    Friend WithEvents ComboBoxShapes As ComboBox
    Friend WithEvents Label11 As Label
    Friend WithEvents GroupBox5 As GroupBox
    Friend WithEvents ButtonRemovePhysics As Button
    Friend WithEvents Label10 As Label
    Friend WithEvents HHNumericUpDown As NumericUpDown
    Friend WithEvents Label9 As Label
    Friend WithEvents OutFilTextbox As TextBox
    Friend WithEvents Label8 As Label
    Friend WithEvents OutDirTextbox As TextBox
    Friend WithEvents GroupBox1 As GroupBox
    Friend WithEvents RenderCheckTexture As CheckBox
    Friend WithEvents TableLayoutPanel1 As TableLayoutPanel
    Friend WithEvents RenderCheckcolors As CheckBox
    Friend WithEvents RenderCheckWeights As CheckBox
    Friend WithEvents RenderCheckZap As CheckBox
    Friend WithEvents RenderCheckMasks As CheckBox
    Friend WithEvents RenderCheckWireframe As CheckBox
    Friend WithEvents RenderCheckHide As CheckBox
    Friend WithEvents ButtonRemoveSHape As Button
    Friend WithEvents ButtonRenameShape As Button
    Friend WithEvents GroupBox2 As GroupBox
    Friend WithEvents TableLayoutPanel2 As TableLayoutPanel
    Friend WithEvents ButtonCancel As Button
    Friend WithEvents ButtonSave As Button
    Friend WithEvents Panel1 As Panel
    Friend WithEvents Label7 As Label
    Friend WithEvents ComboBoxPresets As ComboBox
    Friend WithEvents TableLayoutPanel3 As TableLayoutPanel
    Friend WithEvents ButtonMatCancel As Button
    Friend WithEvents ButtonMatSaveAs As Button
    Friend WithEvents ButtonMatSave As Button
    Friend WithEvents TabControl1 As TabControl
    Friend WithEvents TabPage1 As TabPage
    Friend WithEvents TabPage2 As TabPage
    Friend WithEvents GroupBox3 As GroupBox
    Friend WithEvents ListView1 As ListView
    Friend WithEvents Bone As ColumnHeader
    Friend WithEvents Vertices As ColumnHeader
    Friend WithEvents GroupBox4 As GroupBox
    Friend WithEvents ButtonMaskByBones As Button
    Friend WithEvents Label1 As Label
    Friend WithEvents NumericUpDown1 As NumericUpDown
    Friend WithEvents Label2 As Label
    Friend WithEvents NumericUpDown2 As NumericUpDown
    Friend WithEvents ButtonUnmaskByBones As Button
    Friend WithEvents GroupBox7 As GroupBox
    Friend WithEvents ButtonUnmaskAll As Button
    Friend WithEvents ButtonMaskAll As Button
    Friend WithEvents ButtonInvertMask As Button
    Friend WithEvents GroupBox8 As GroupBox
    Friend WithEvents ListView2 As ListView
    Friend WithEvents Zap As ColumnHeader
    Friend WithEvents ColumnHeader2 As ColumnHeader
    Friend WithEvents RadioButton2 As RadioButton
    Friend WithEvents RadioButton1 As RadioButton
    Friend WithEvents ZapCreate As Button
    Friend WithEvents ZapExclude As Button
    Friend WithEvents ZapInclude As Button
    Friend WithEvents ZapLoad As Button
    Friend WithEvents Zap_Fix As RadioButton
    Friend WithEvents Zap_Zap As RadioButton
    Friend WithEvents ZapInverted As CheckBox
    Friend WithEvents GroupBoxZaps As GroupBox
    Friend WithEvents Label5 As Label
    Friend WithEvents Label4 As Label
    Friend WithEvents Label3 As Label
    Friend WithEvents IncrementalCheck As CheckBox
    Friend WithEvents Fix_Z As NumericUpDown
    Friend WithEvents Fix_Y As NumericUpDown
    Friend WithEvents Fix_X As NumericUpDown
    Friend WithEvents DeleteZap As Button
    Friend WithEvents ButtonClearZap As Button
    Friend WithEvents ButtonCopyPath As Button
    Friend WithEvents TabPage3 As TabPage
    Friend WithEvents TableLayoutPanel4 As TableLayoutPanel
    Friend WithEvents Panel2 As Panel
    Friend WithEvents ButtonMatLoad As Button
    Friend WithEvents TableLayoutPanel5 As TableLayoutPanel
    Friend WithEvents ButtonCancelPreset As Button
    Friend WithEvents ButtonSaveAsPreset As Button
    Friend WithEvents ButtonSavePreset As Button
    Friend WithEvents CheckBoxIncNIF As CheckBox
    Friend WithEvents CheckBoxIncSlid As CheckBox
    Friend WithEvents SplitContainer1 As SplitContainer
    Friend WithEvents CheckBoxIncGroups As CheckBox
    Friend WithEvents ButtondelPreset As Button
    Friend WithEvents Label6 As Label
    Friend WithEvents RenderCheckVertexColors As CheckBox
    Friend WithEvents SingleBoneCheck As CheckBox
    Friend WithEvents CheckBoxInflate As CheckBox
    Friend WithEvents ButtonMakeGradient As Button
    Friend WithEvents Label16 As Label
    Friend WithEvents ButtonGrowMask As Button
    Friend WithEvents NumericMaskRadius As NumericUpDown
    Friend WithEvents Label17 As Label
    Friend WithEvents ButtonShrinkMask As Button
    Friend WithEvents Label18 As Label
    Friend WithEvents LabelSkeletonOffset As Label
    Friend WithEvents TrackBar1 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents ButonMatBackToOriginal As Button
    Friend WithEvents ColorComboBox1 As ColorComboBox
    Friend WithEvents TabPage4 As TabPage
    Friend WithEvents TabPage5 As TabPage
    Friend WithEvents ButtonMaskOccluded As Button
    Friend WithEvents ButtonConform As Button
    Friend WithEvents ButtonSplitShape As Button
    Friend WithEvents ButtonMergeShapes As Button
    Friend WithEvents btnConvertShader As Button
    Friend WithEvents ButtonCloneShape As Button
    Friend WithEvents LabelConvertShaderMotivo As Label
    Friend WithEvents btnConvertToRenderable As Button
    Friend WithEvents btnMakeHelper As Button
    Friend WithEvents GroupBox9 As GroupBox
    Friend WithEvents TableLayoutPanel6 As TableLayoutPanel
    Friend WithEvents PoseBakeButton As Button
    Friend WithEvents PoseSaveAsButton As Button
    Friend WithEvents PoseSaveButton As Button
    Friend WithEvents PoseDeleteButton As Button
    Friend WithEvents GroupBox10 As GroupBox
    Friend WithEvents TreeViewSkeleton As TreeView
    Friend WithEvents RecalculateNormalsCheck As CheckBox
    Friend WithEvents Label15 As Label
    Friend WithEvents ComboBoxPoses As ComboBox
    Friend WithEvents GroupBox11 As GroupBox
    Friend WithEvents TrackBar2 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents Label25 As Label
    Friend WithEvents Label24 As Label
    Friend WithEvents Label23 As Label
    Friend WithEvents Label22 As Label
    Friend WithEvents Label21 As Label
    Friend WithEvents Label20 As Label
    Friend WithEvents Label19 As Label
    Friend WithEvents TrackBar8 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents TrackBar7 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents TrackBar6 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents TrackBar5 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents TrackBar4 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents TrackBar3 As FO4_Base_Library.TinySliderTextBox
    Friend WithEvents ButtonClearPoseTransforms As Button
    Friend WithEvents ButtonClearBoneTransform As Button
    Friend WithEvents ButtonReloadPose As Button
    Friend WithEvents Button7 As Button
    Friend WithEvents PoseUnBakeButton As Button
    Friend WithEvents PoseUnBakeShapeButton As Button
    Friend WithEvents PoseBakeShapeButton As Button
    Friend WithEvents CheckBoxSaveSAF As CheckBox
    Friend WithEvents ButtonReloadBonePose As Button
    Friend WithEvents CheckBoxZappedShapes As CheckBox
    Friend WithEvents Button9 As Button
    Friend WithEvents CheckBoxPreventMorph As CheckBox
    Friend WithEvents GroupBox12 As GroupBox
    Friend WithEvents Label28 As Label
    Friend WithEvents TextBox2 As TextBox
    Friend WithEvents GroupBox13 As GroupBox
    Friend WithEvents CheckBoxGenweight As CheckBox
    Friend WithEvents ComboBoxSize As ComboBox
    Friend WithEvents ButtonRenderScreenshot As Button
    Friend WithEvents Label34 As Label
    Friend WithEvents ComboBox1 As ComboBox
    Friend WithEvents ComboBoxAllXYZ As ComboBox
    Friend WithEvents ButtonClickAll As Button
    Friend WithEvents ToolTip1 As ToolTip
    Friend WithEvents CheckBoxRenderFloor As CheckBox
    Friend WithEvents Button10 As Button

End Class

