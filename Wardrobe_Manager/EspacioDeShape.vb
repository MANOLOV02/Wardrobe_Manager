Imports System.Numerics
Imports NiflySharp.Blocks
Imports FO4_Base_Library
Imports Matrix3d = OpenTK.Mathematics.Matrix3d
Imports Matrix4d = OpenTK.Mathematics.Matrix4d
Imports Vector3d = OpenTK.Mathematics.Vector3d

''' <summary>WHERE THE GAME DRAWS EACH VERTEX of a shape: the space in which Wardrobe Manager moves geometry between two shapes (merge) and
''' compares them (conform). pre-S7 paso 14, decisions of the user of 16-dic (pre_s7\decisiones_usuario.md «16-dic (paso 14), referencia =
''' juego»): the reference is the GAME, not BodySlide - what was transcribed of Outfit Studio (the median shape transform, nifly's 1e-4,
''' NiSkinData's global transform, the custom bone hung from its NIF parent, «apply the shape transform to both and clear it») is gone.
'''
''' <para><b>The drawn position of a vertex.</b> The engine draws a skinned vertex with the PALETTE of each of its bones, which it copies
''' as is to the shader (Fallout 4 0x14182E190, Skyrim SE 0x141015800): <c>Σ w · palette(bone)</c> applied to the vertex, with the weights the
''' game reads (<c>SkinningHelper.PielQueDibujaElJuego</c>). Each bone's world is the one the biped gives it when it puts the piece on the
''' actor (<c>SkinningHelper.PaletasDelJuego</c>: a skeleton bone by name; one the skeleton does not have, hung at [biped+8] with its local and
''' its subtree, Fallout 4 0x14035F9B3..9C8, Skyrim SE 0x14021D810..81E; one the game does not hang - a Skyrim SE physics bone, a shape the
''' biped leaves out - at its file position, as the view draws it). The rig is the chosen skeleton (<c>RigElegido</c>), its [biped+8] the node
''' «Root» / «NPC Root [Root]» (<c>GameAttachLaw.NodoDelBipedDelRig</c>). A shape without skin is drawn where the view draws it
''' (<c>SkinningHelper.MundoDibujado</c>: its chain with its NiTransformControllers at rest).</para>
'''
''' <para><b>Moving geometry.</b> A vertex goes from one shape to another through the drawn space: from where the game draws it in the
''' first shape to the coordinates the second needs for the game to draw it at the same place, bone by bone (<c>Traspaso</c>). A vertex
''' drawn with the same palette bits in both is not touched. Shapes without a bone in common go the same way.</para></summary>
Public NotInheritable Class EspacioDeShape

    Private Sub New()
    End Sub

    ' ═══════════════════════════════════════════════════════════════════════════════════════════════
    ' The drawn space of one shape
    ' ═══════════════════════════════════════════════════════════════════════════════════════════════

    ''' <summary>How the game draws one shape: the palette of each bone of its skin (index = the vertices' bone index) and the bones, or,
    ''' without skin, the world of its chain; and the per-vertex skin the game reads.</summary>
    Public NotInheritable Class EspacioDibujado
        ''' <summary>The engine palette of each palette index (row vector, as SkinningHelper.PaletaDelMotor); Nothing without skin.</summary>
        Public ReadOnly Paletas As Matrix4d()
        ''' <summary>The bone of each palette index (the biped looks bones up by name, case-insensitive: the BSFixedString pool).</summary>
        Public ReadOnly Huesos As IReadOnlyList(Of NiNode)
        ''' <summary>Without skin: where the view draws the shape (SkinningHelper.MundoDibujado: its chain with its NiTransformControllers at rest).</summary>
        Public ReadOnly Mundo As Transform_Class
        ''' <summary>The per-vertex skin the game reads (palette indices and weights).</summary>
        Public ReadOnly Piel As ShapeSkinningData
        ''' <summary>skin sin huesos (user decision rev-skin-02 of 17-dec-2026): a skin the engine cannot use (EngineSkinLaw.BonesVerdictOf not
        ''' None) - drawn in no view; it enters as it is in the file, unplaced (SkinnedGeometry.SinColocar: the same rule as the extraction),
        ''' without palettes, its world the identity (the file's space).</summary>
        Public ReadOnly SinColocar As Boolean

        Public Sub New(paletas As Matrix4d(), huesos As IReadOnlyList(Of NiNode), mundo As Transform_Class, piel As ShapeSkinningData,
                       Optional sinColocar As Boolean = False)
            Me.Paletas = paletas : Me.Huesos = huesos : Me.Mundo = mundo : Me.Piel = piel : Me.SinColocar = sinColocar
        End Sub

        Public ReadOnly Property ConPiel As Boolean
            Get
                Return Paletas IsNot Nothing
            End Get
        End Property

        ''' <summary>The palette of index <paramref name="k"/> (an index out of the palette draws nothing: zero).</summary>
        Public Function Paleta(k As Integer) As Matrix4d
            Return If(k >= 0 AndAlso k < Paletas.Length, Paletas(k), New Matrix4d())
        End Function

        ''' <summary>The (palette index, weight) of each weighted slot of vertex <paramref name="i"/>.</summary>
        Public Function Influencias(i As Integer) As List(Of (Indice As Integer, Peso As Double))
            Dim r As New List(Of (Indice As Integer, Peso As Double))
            Dim wpv = Piel.WeightsPerVertex
            If Piel.BoneIndices Is Nothing OrElse Piel.BoneWeights Is Nothing OrElse wpv <= 0 Then Return r
            Dim b = i * wpv
            If b + wpv > Piel.BoneIndices.Length OrElse b + wpv > Piel.BoneWeights.Length Then Return r
            For j = 0 To wpv - 1
                Dim w = CDbl(CSng(Piel.BoneWeights(b + j)))
                If w <> 0.0 Then r.Add((CInt(Piel.BoneIndices(b + j)), w))
            Next
            Return r
        End Function
    End Class

    ''' <summary>The affine map of a drawn position: p = v · L + T (row vector, the palettes' convention).</summary>
    Public Structure Afin
        Public L As Matrix3d
        Public T As Vector3d
        Public Function Punto(v As Vector3) As Vector3d
            Return New Vector3d(v.X, v.Y, v.Z) * L + T
        End Function
    End Structure

    ''' <summary>Σ w · M of the given palettes: the linear rows and the translation row (the game does not divide by Σ w).</summary>
    Public Shared Function Mezcla(infl As List(Of (Indice As Integer, Peso As Double)), paleta As Func(Of Integer, Matrix4d)) As Afin
        Dim a(8) As Double
        Dim t = Vector3d.Zero
        For Each x In infl
            Dim m = paleta(x.Indice)
            Dim w = x.Peso
            a(0) += m.M11 * w : a(1) += m.M12 * w : a(2) += m.M13 * w
            a(3) += m.M21 * w : a(4) += m.M22 * w : a(5) += m.M23 * w
            a(6) += m.M31 * w : a(7) += m.M32 * w : a(8) += m.M33 * w
            t += New Vector3d(m.M41 * w, m.M42 * w, m.M43 * w)
        Next
        Dim l As New Matrix3d(a(0), a(1), a(2), a(3), a(4), a(5), a(6), a(7), a(8))
        Return New Afin With {.L = l, .T = t}
    End Function

    Public Shared Function DeMatriz(m As Matrix4d) As Afin
        Return New Afin With {.L = New Matrix3d(m.M11, m.M12, m.M13, m.M21, m.M22, m.M23, m.M31, m.M32, m.M33), .T = New Vector3d(m.M41, m.M42, m.M43)}
    End Function

    ''' <summary>The drawn map of vertex <paramref name="i"/> of <paramref name="e"/>: its palettes, or the chain's world without skin.</summary>
    Public Shared Function AfinDelVertice(e As EspacioDibujado, i As Integer) As Afin
        If Not e.ConPiel Then Return DeMatriz(e.Mundo.ToMatrix4d())
        Return Mezcla(e.Influencias(i), AddressOf e.Paleta)
    End Function

    ''' <summary>The chosen rig (SkeletonInstance.Default, the one seat that decides the skeleton: LoadFromConfig) with its [biped+8] written
    ''' (GameAttachLaw.NodoDelBipedDelRig: «Root» / «NPC Root [Root]», else the file's root); Nothing with no loadable skeleton (the empty
    ''' configuration): every bone is then drawn at its file position.</summary>
    Private Shared Function RigElegido() As SkeletonInstance
        If Not SkeletonInstance.Default.HasSkeleton Then SkeletonInstance.Default.LoadFromConfig(False, False)
        If Not SkeletonInstance.Default.HasSkeleton Then Return Nothing
        SkeletonInstance.Default.NodoDelBiped = GameAttachLaw.NodoDelBipedDelRig(SkeletonInstance.Default)
        Return SkeletonInstance.Default
    End Function

    ''' <summary>The drawn space of each given shape of one sliderSet (its NIF goes to the biped as one piece: the order of the mount
    ''' matters for the bones the skeleton does not have).</summary>
    Public Shared Function EspaciosDibujados(shapes As IEnumerable(Of Shape_class), sliderSet As SliderSet_Class) As Dictionary(Of Shape_class, EspacioDibujado)
        Dim r As New Dictionary(Of Shape_class, EspacioDibujado)(ReferenceEqualityComparer.Instance)
        Dim nif = sliderSet?.NIFContent
        If nif Is Nothing Then Return r
        Dim paletas = SkinningHelper.PaletasDelJuego(nif, RigElegido(), Config_App.Current?.FO4EDataPath)
        For Each s In shapes
            Dim ns = s?.RelatedNifShape
            If ns Is Nothing Then Continue For
            Dim p As (Huesos As IReadOnlyList(Of NiNode), Paletas As Matrix4d()) = Nothing
            If EngineSkinLaw.BonesVerdictOf(s).Fault <> EngineSkinLaw.SkinBonesFault.None Then
                ' rev-skin-02 (user decision of 17-dec-2026): a skin the engine cannot use enters as it is in the file - unplaced (the
                ' extraction's SinColocar, the same rule), no palettes, the identity world: compared as a shape without skin
                r(s) = New EspacioDibujado(Nothing, Array.Empty(Of NiNode)(), New Transform_Class(), ShapeSkinningData.Empty, sinColocar:=True)
            ElseIf paletas.TryGetValue(ns, p) Then
                r(s) = New EspacioDibujado(p.Paletas, p.Huesos, Nothing, SkinningHelper.PielQueDibujaElJuego(s.IR_Geometry))
            Else
                ' rev14-03 (a), decision of 17-dic: where the view draws it (SkinningHelper.MundoDibujado = ShapeGlobalTransform: the chain with
                ' its NiTransformControllers at rest), the one seat
                r(s) = New EspacioDibujado(Nothing, Array.Empty(Of NiNode)(), SkinningHelper.MundoDibujado(s), ShapeSkinningData.Empty)
            End If
        Next
        Return r
    End Function

    ' ═══════════════════════════════════════════════════════════════════════════════════════════════
    ' «The same space», the game's criterion (EspacioDeShapeGate's verdict)
    ' ═══════════════════════════════════════════════════════════════════════════════════════════════

    ''' <summary>Whether two shapes are drawn alike for the vertices they would exchange: for every bone they share (by name, case-insensitive,
    ''' as the biped looks bones up) the palettes are the same bits; with no bone in common nothing a vertex carries changes place (True). Two
    ''' shapes without skin: their worlds are the same bits (rotation, translation, scale). One with skin and one without are drawn by
    ''' different means (palettes / the chain's world): not the same space.</summary>
    Public Shared Function MismoEspacio(a As EspacioDibujado, b As EspacioDibujado) As Boolean
        If a Is Nothing OrElse b Is Nothing Then Return a Is b
        If Not a.ConPiel AndAlso Not b.ConPiel Then Return PalabrasDelMundo(a.Mundo).SequenceEqual(PalabrasDelMundo(b.Mundo))
        If a.ConPiel <> b.ConPiel Then Return False
        Dim porNombre As New Dictionary(Of String, List(Of Matrix4d))(StringComparer.OrdinalIgnoreCase)
        For k = 0 To Math.Min(a.Huesos.Count, a.Paletas.Length) - 1
            Dim n = a.Huesos(k)?.Name?.String
            If n Is Nothing Then Continue For
            Dim l As List(Of Matrix4d) = Nothing
            If Not porNombre.TryGetValue(n, l) Then l = New List(Of Matrix4d) : porNombre(n) = l
            l.Add(a.Paletas(k))
        Next
        For k = 0 To Math.Min(b.Huesos.Count, b.Paletas.Length) - 1
            Dim n = b.Huesos(k)?.Name?.String
            Dim l As List(Of Matrix4d) = Nothing
            If n Is Nothing OrElse Not porNombre.TryGetValue(n, l) Then Continue For
            For Each m In l
                If Not MismosBits(m, b.Paletas(k)) Then Return False
            Next
        Next
        Return True
    End Function

    ''' <summary>The bits of a world: the rotation by rows (M11 M12 M13 M21 ...), the translation, the scale.</summary>
    Public Shared Function PalabrasDelMundo(t As Transform_Class) As Integer()
        Dim r = t.Rotation
        Return {r.M11, r.M12, r.M13, r.M21, r.M22, r.M23, r.M31, r.M32, r.M33, t.Translation.X, t.Translation.Y, t.Translation.Z, t.Scale}.
               Select(Function(x) BitConverter.SingleToInt32Bits(x)).ToArray()
    End Function

    ''' <summary>The bits of a palette: the engine's 3 rows of 4 lanes (row r = column r of the app's matrix).</summary>
    Public Shared Function PalabrasDePaleta(m As Matrix4d) As Integer()
        Dim w(11) As Integer
        For r = 0 To 2
            For c = 0 To 3
                w(r * 4 + c) = BitConverter.SingleToInt32Bits(CSng(m(c, r)))
            Next
        Next
        Return w
    End Function

    Public Shared Function MismosBits(a As Matrix4d, b As Matrix4d) As Boolean
        For r = 0 To 3
            For c = 0 To 3
                If BitConverter.DoubleToInt64Bits(a(r, c)) <> BitConverter.DoubleToInt64Bits(b(r, c)) Then Return False
            Next
        Next
        Return True
    End Function

    ' ═══════════════════════════════════════════════════════════════════════════════════════════════
    ' Moving a vertex from one shape to another through the drawn space
    ' ═══════════════════════════════════════════════════════════════════════════════════════════════

    ''' <summary>The map of one vertex from the coordinates of the shape it comes from to those of the shape it goes to, through where the game
    ''' draws it: v -&gt; ((v · Lo + To) − Td) · Ld⁻¹, o = how it is drawn now, d = how it will be drawn (the same weights, the destination's
    ''' palettes). Identidad when both draw it with the same bits (not touched); SinMapa when the destination's map is singular (no weight,
    ''' or bones that collapse it): left as it is.</summary>
    Public Structure Traspaso
        Public Identidad As Boolean
        Public SinMapa As Boolean
        Public Origen As Afin
        Public DestinoInv As Matrix3d
        Public DestinoT As Vector3d
        ''' <summary>The linear part of the whole map (directions and deltas): Lo · Ld⁻¹.</summary>
        Public Lineal As Matrix3d

        Public ReadOnly Property Mueve As Boolean
            Get
                Return Not Identidad AndAlso Not SinMapa
            End Get
        End Property

        Public Function Punto(v As Vector3) As Vector3
            If Not Mueve Then Return v
            Dim q = (Origen.Punto(v) - DestinoT) * DestinoInv
            Return New Vector3(CSng(q.X), CSng(q.Y), CSng(q.Z))
        End Function

        ''' <summary>A delta (a slider's): the linear map, without the translation.</summary>
        Public Function Delta(d As Vector3) As Vector3
            If Not Mueve Then Return d
            Dim q = New Vector3d(d.X, d.Y, d.Z) * Lineal
            Return New Vector3(CSng(q.X), CSng(q.Y), CSng(q.Z))
        End Function

        ''' <summary>A tangent or bitangent: the linear map, renormalized (the app's rule, see <see cref="Normal"/>).</summary>
        Public Function Direccion(d As Vector3) As Vector3
            If Not Mueve Then Return d
            Return Normalizada(New Vector3d(d.X, d.Y, d.Z) * Lineal, d)
        End Function

        ''' <summary>A normal: by the inverse transpose of the linear map, renormalized. The APP's rule, not the game's (decision of the user
        ''' of 17-dic, rev14-02: «lo de normales es propio de la app por los morphs»): the morphs move the vertices and the app keeps the
        ''' normals and tangents itself, with the law its skinning uses (FastSkin: N' = cofactors / det = the inverse transpose, the tangents
        ''' by the matrix, each renormalized).</summary>
        Public Function Normal(n As Vector3) As Vector3
            If Not Mueve Then Return n
#If DEBUG Then
            ' EspacioDeShapeGate [traspaso]'s directed mutant (rev14-02): the normal by the linear map itself, without the inverse transpose
            If WM_RenderExtensions.GateMutantOn("eds-normal-sin-inversa") Then Return Normalizada(New Vector3d(n.X, n.Y, n.Z) * Lineal, n)
#End If
            Dim inv = Lineal.Inverted()
            inv.Transpose()
            Return Normalizada(New Vector3d(n.X, n.Y, n.Z) * inv, n)
        End Function

        Private Shared Function Normalizada(q As Vector3d, original As Vector3) As Vector3
            Dim l = q.Length
            If l = 0.0 OrElse Double.IsNaN(l) OrElse Double.IsInfinity(l) Then Return original
            q /= l
            Return New Vector3(CSng(q.X), CSng(q.Y), CSng(q.Z))
        End Function
    End Structure

    Private Shared Function Singular(m As Matrix3d) As Boolean
        Dim det = m.Determinant
        Return det = 0.0 OrElse Double.IsNaN(det) OrElse Double.IsInfinity(det)
    End Function

    ''' <summary>The Traspaso of a vertex drawn with <paramref name="infl"/>, from <paramref name="origen"/>'s palettes to
    ''' <paramref name="destino"/>'s (a palette index of the vertex -&gt; its palette; Nothing for a shape without skin, drawn by its chain's
    ''' world <paramref name="mundoOrigen"/> / <paramref name="mundoDestino"/>).</summary>
    Public Shared Function TraspasoDe(infl As List(Of (Indice As Integer, Peso As Double)),
                                      origen As Func(Of Integer, Matrix4d), mundoOrigen As Transform_Class,
                                      destino As Func(Of Integer, Matrix4d), mundoDestino As Transform_Class) As Traspaso
        Dim t As New Traspaso()
#If DEBUG Then
        ' EspacioDeShapeGate's directed mutant (pre-S7 paso 14): the vertex copied as is, as before the drawn space (the coordinates of the
        ' shape it comes from taken as the destination's)
        If WM_RenderExtensions.GateMutantOn("eds-sin-dibujo") Then t.Identidad = True : Return t
#End If
        If origen IsNot Nothing AndAlso destino IsNot Nothing Then
            t.Identidad = infl.All(Function(x) MismosBits(origen(x.Indice), destino(x.Indice)))
        ElseIf origen Is Nothing AndAlso destino Is Nothing Then
            t.Identidad = MismosBits(mundoOrigen.ToMatrix4d(), mundoDestino.ToMatrix4d())
        End If
        If t.Identidad Then Return t
        Dim o = If(origen Is Nothing, DeMatriz(mundoOrigen.ToMatrix4d()), Mezcla(infl, origen))
        Dim d = If(destino Is Nothing, DeMatriz(mundoDestino.ToMatrix4d()), Mezcla(infl, destino))
        If Singular(d.L) Then t.SinMapa = True : Return t
        t.Origen = o
        t.DestinoInv = d.L.Inverted()
        t.DestinoT = d.T
        t.Lineal = o.L * t.DestinoInv
        Return t
    End Function

    ''' <summary>Merge: the map of each donor vertex to the target's coordinates through where the game draws it, with the donor's vertices,
    ''' normals, tangents and bitangents (<paramref name="arreglos"/>, its snapshot) moved in place. The merged shape draws a donor vertex with
    ''' the target's palette on a bone both share and with the donor's own on the donor's other bones (<paramref name="paletaFusionada"/>: the
    ''' donor's palette index -&gt; the palette the merged skin gives it). The caller moves the donor's position deltas with the same maps
    ''' (Traspaso.Delta).</summary>
    Public Shared Function TraspasarDonante(donante As EspacioDibujado, target As EspacioDibujado, paletaFusionada As Func(Of Integer, Matrix4d),
                                            arreglos As ShapeArrays) As Traspaso()
        Dim n = If(arreglos?.Positions?.Count, 0)
        Dim origen As Func(Of Integer, Matrix4d) = If(donante.ConPiel, New Func(Of Integer, Matrix4d)(AddressOf donante.Paleta), Nothing)
        Dim destino As Func(Of Integer, Matrix4d) = If(target.ConPiel AndAlso donante.ConPiel, paletaFusionada, Nothing)
        Dim mapas(n - 1) As Traspaso
        For i = 0 To n - 1
            Dim m = TraspasoDe(donante.Influencias(i), origen, donante.Mundo, destino, target.Mundo)
            mapas(i) = m
            arreglos.Positions(i) = m.Punto(arreglos.Positions(i))
            If arreglos.Normals IsNot Nothing AndAlso i < arreglos.Normals.Count Then arreglos.Normals(i) = m.Normal(arreglos.Normals(i))
            If arreglos.Tangents IsNot Nothing AndAlso i < arreglos.Tangents.Count Then arreglos.Tangents(i) = m.Direccion(arreglos.Tangents(i))
            If arreglos.Bitangents IsNot Nothing AndAlso i < arreglos.Bitangents.Count Then arreglos.Bitangents(i) = m.Direccion(arreglos.Bitangents(i))
        Next
        Return mapas
    End Function

    ''' <summary>Conform: the positions of a shape where the game draws them (each vertex by its own palettes, or the chain's world).</summary>
    Public Shared Function PosicionesDibujadas(e As EspacioDibujado, posiciones As IList(Of Vector3)) As Vector3()
        Dim r(posiciones.Count - 1) As Vector3
        For i = 0 To posiciones.Count - 1
            Dim p = AfinDelVertice(e, i).Punto(posiciones(i))
            r(i) = New Vector3(CSng(p.X), CSng(p.Y), CSng(p.Z))
        Next
        Return r
    End Function

    ''' <summary>Conform: a delta of vertex <paramref name="i"/> of a shape, taken to the drawn space (its drawn linear map).</summary>
    Public Shared Function DeltaHaciaElDibujo(e As EspacioDibujado, i As Integer, d As Vector3) As Vector3
        Dim q = New Vector3d(d.X, d.Y, d.Z) * AfinDelVertice(e, i).L
        Return New Vector3(CSng(q.X), CSng(q.Y), CSng(q.Z))
    End Function

    ''' <summary>Conform: a delta of vertex <paramref name="i"/> in the drawn space, taken to the shape's coordinates (the inverse of its drawn
    ''' linear map); a vertex the shape draws with a singular map keeps the delta as it is.</summary>
    Public Shared Function DeltaDesdeElDibujo(e As EspacioDibujado, i As Integer, d As Vector3) As Vector3
        Dim a = AfinDelVertice(e, i)
        If Singular(a.L) Then Return d
        Dim q = New Vector3d(d.X, d.Y, d.Z) * a.L.Inverted()
        Return New Vector3(CSng(q.X), CSng(q.Y), CSng(q.Z))
    End Function

End Class
