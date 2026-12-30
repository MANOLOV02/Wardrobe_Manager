' Version Uploaded of Wardrobe 3.2.0
Imports System.Linq
Imports System.Numerics
Imports NiflySharp
Imports NiflySharp.Blocks
Imports NiflySharp.Structs

Public NotInheritable Class PhysicsWeightCollapseHelper
    Private Const WeightEpsilon As Single = 0.0001F

    Private Sub New()
    End Sub

    Public Shared Function TryCollapseInjectedWeightsBeforeRemovingPhysics(slider As SliderSet_Class, ByRef report As String) As Boolean
        Return TryCollapseInjectedWeightsInternal(slider, report, False)
    End Function

    Public Shared Function TryCollapseInjectedWeightsAndExpandPaletteBeforeRemovingPhysics(slider As SliderSet_Class, ByRef report As String) As Boolean
        Return TryCollapseInjectedWeightsInternal(slider, report, True)
    End Function

    Private Shared Function TryCollapseInjectedWeightsInternal(slider As SliderSet_Class, ByRef report As String, allowPaletteExpansion As Boolean) As Boolean
        report = ""
        If slider Is Nothing OrElse slider.NIFContent Is Nothing Then
            report = "The current slider set has no loaded NIF content."
            Return False
        End If

        Dim clothBlocks = slider.NIFContent.Blocks.OfType(Of BSClothExtraData)().ToList()
        If clothBlocks.Count = 0 Then
            report = "The current project has no BSClothExtraData blocks."
            Return True
        End If

        If SkeletonInstance.Default.HasSkeleton = False AndAlso SkeletonInstance.Default.LoadFromConfig(False, False) = False Then
            report = "The base skeleton could not be loaded."
            Return False
        End If

        SkeletonInstance.Default.PrepareForShapes(slider.Shapes)

        Dim injectedReplacementMap = BuildInjectedBoneReplacementMap(slider)
        Dim plans As New List(Of ShapeRewritePlan)
        Dim touchedShapes = 0
        Dim touchedVertices = 0

        For Each shape In slider.Shapes
            Dim plan = PlanShapeRewrite(shape, injectedReplacementMap, allowPaletteExpansion, report)
            If plan Is Nothing Then
                If String.IsNullOrWhiteSpace(report) = False Then Return False
                Continue For
            End If
            plans.Add(plan)
            touchedShapes += 1
            touchedVertices += plan.RewrittenVertexIndices.Count
        Next

        If plans.Count = 0 Then
            report = "No injected cloth-bone weights were found in the loaded shapes."
            Return True
        End If

        For Each plan In plans
            If ApplyShapeRewritePlan(plan, report) = False Then Return False
        Next

        report = $"Collapsed injected cloth weights on {touchedShapes} shape(s) and rewrote {touchedVertices} vertex/vertices."
        Return True
    End Function

    ' ─── Pesos por nombre de hueso (LayeringSession) ─────────────────────────

    ''' <summary>Los pesos de cada vertice por nombre de hueso; <paramref name="nVerts"/> entradas, Nothing en las de una forma sin skin.</summary>
    Friend Shared Function LeerPesos(shape As Shape_class, nVerts As Integer) As List(Of (Hueso As String, Peso As Single))()
        Dim r(nVerts - 1) As List(Of (Hueso As String, Peso As Single))
        Dim context As ShapeAccessContext = Nothing, report As String = ""
        If Not TryResolveShapeContext(shape, context, report) Then Return r
        For v = 0 To Math.Min(nVerts, context.SourceInfluences.Count) - 1
            Dim lista As New List(Of (Hueso As String, Peso As Single))(4)
            For Each i In context.SourceInfluences(v)
                If i.PaletteIndex >= 0 AndAlso i.PaletteIndex < context.BoneNames.Count Then lista.Add((NormalizeBoneName(context.BoneNames(i.PaletteIndex)), i.Weight))
            Next
            r(v) = lista
        Next
        Return r
    End Function

    ''' <summary>Reescribe en memoria los pesos de los vertices de <paramref name="nuevos"/> (los 4 mayores, normalizados: la ley de
    ''' BoneInfluencePacker), agregando a la paleta los huesos que falten. Devuelve los vertices que quedaron como estaban: usan un hueso
    ''' que no esta en el esqueleto, o la forma no tiene skin o no le queda lugar en la paleta.</summary>
    Friend Shared Function ReescribirPesos(shape As Shape_class, nuevos As Dictionary(Of Integer, List(Of (Hueso As String, Peso As Single)))) As List(Of Integer)
        Dim context As ShapeAccessContext = Nothing, report As String = ""
        If Not SkeletonInstance.Default.HasSkeleton AndAlso Not SkeletonInstance.Default.LoadFromConfig(False, False) Then Return nuevos.Keys.ToList()
        SkeletonInstance.Default.PrepareForShapes(shape.ParentSliderSet.Shapes)
        If Not TryResolveShapeContext(shape, context, report) Then Return nuevos.Keys.ToList()

        Dim plan As New ShapeRewritePlan With {.Shape = shape, .NifShape = context.NifShape, .Geometry = context.Geometry, .Skin = context.Skin,
                                               .AllVertexInfluences = CloneInfluenceSnapshot(context.SourceInfluences), .SoloLosReescritos = True}
        Dim palette As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
        For i = 0 To context.BoneNames.Count - 1
            Dim nombre = NormalizeBoneName(context.BoneNames(i))
            If nombre <> "" Then palette.TryAdd(nombre, i)
        Next
        Dim omitidos As New List(Of Integer)
        For Each kv In nuevos
            Dim faltan = kv.Value.Select(Function(w) NormalizeBoneName(w.Hueso)).
                Where(Function(h) Not palette.ContainsKey(h)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            If kv.Key >= plan.AllVertexInfluences.Count OrElse
               (faltan.Count > 0 AndAlso Not EntraEnLaPaleta(shape, context.BoneNames.Count + plan.MissingPaletteBones.Count + faltan.Count)) OrElse
               faltan.Any(Function(h) Not SePuedeAgregar(shape, h)) Then
                omitidos.Add(kv.Key)
                Continue For
            End If
            For Each h In faltan
                palette(h) = context.BoneNames.Count + plan.MissingPaletteBones.Count
                plan.MissingPaletteBones.Add(h)
            Next
            Dim mapa As New Dictionary(Of Integer, Single)
            For Each w In kv.Value
                AddWeight(mapa, palette(NormalizeBoneName(w.Hueso)), w.Peso)
            Next
            plan.AllVertexInfluences(kv.Key) = ConvertInfluenceMapToOrderedList(mapa, 4, True)
            plan.RewrittenVertexIndices.Add(kv.Key)
        Next
        If plan.RewrittenVertexIndices.Count = 0 Then Return omitidos
        If Not ApplyShapeRewritePlan(plan, report) Then Throw New InvalidOperationException(report)
        Return omitidos
    End Function

    ''' <summary>El hueso tiene un nodo que poner en la paleta (el del NIF, o el del esqueleto) y de ahi sale su bind (<see cref="BindDe"/>).</summary>
    Private Shared Function SePuedeAgregar(shape As Shape_class, hueso As String) As Boolean
        If hueso = "" Then Return False
        If shape.ParentSliderSet.NIFContent.FindBlockByName(Of NiNode)(hueso) IsNot Nothing Then Return True
        Return SkeletonInstance.Default.SkeletonDictionary.ContainsKey(hueso) AndAlso SkeletonInstance.Default.Skeleton?.FindBlockByName(Of NiNode)(hueso) IsNot Nothing
    End Function

    ''' <summary>Devuelve a la forma los pesos que tenia. Los huesos agregados a la paleta quedan, sin uso: los indices de antes siguen valiendo.</summary>
    Friend Shared Sub RestaurarPesos(shape As Shape_class, antes As ShapeSkinningData)
        Dim nifShape = shape.RelatedNifShape
        Dim skin = ResolveSkin(shape, nifShape)
        If skin Is Nothing Then Return
        antes.BoneRefIndices = If(skin.Bones?.Indices?.Select(Function(i) CInt(i))?.ToArray(), Array.Empty(Of Integer)())
        shape.IR_Geometry.SetSkinning(antes)
        nifShape.UpdateBounds()
        If TypeOf skin Is NiSkinInstance Then shape.ParentSliderSet.NIFContent.UpdateSkinPartitions(nifShape)
    End Sub

    Private Shared Function BuildInjectedBoneReplacementMap(slider As SliderSet_Class) As Dictionary(Of String, Dictionary(Of String, Single))
        Dim result As New Dictionary(Of String, Dictionary(Of String, Single))(StringComparer.OrdinalIgnoreCase)
        Dim injectedUsedByShapes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For Each shape In slider.Shapes
            For Each boneName In GetShapeBoneNames(shape)
                Dim normalized = NormalizeBoneName(boneName)
                If String.IsNullOrWhiteSpace(normalized) Then Continue For
                If SkeletonInstance.Default.IsInjectedBone(normalized) Then injectedUsedByShapes.Add(normalized)
            Next
        Next

        For Each cloth In slider.NIFContent.Blocks.OfType(Of BSClothExtraData)()
            Try
                Dim package = HclClothPackageParser_Class.Parse(HkxPackfileParser_Class.Parse(cloth))
                For Each config In package.ClothConfigs
                    Dim vertexDist = BuildObjectSpaceSkinVertexDistributions(config?.ObjectSpaceSkin)
                    If config?.SimpleMeshBoneDeform Is Nothing Then Continue For

                    For Each mapping In config.SimpleMeshBoneDeform.BoneMappings
                        Dim boneName = NormalizeBoneName(mapping?.BoneName)
                        If String.IsNullOrWhiteSpace(boneName) Then Continue For

                        Dim dist = CollapseToNonInjectedBones(BuildReplacementFromTriangleMapping(mapping, vertexDist))
                        If dist.Count = 0 Then Continue For

                        Dim current As Dictionary(Of String, Single) = Nothing
                        If result.TryGetValue(boneName, current) = False OrElse IsBetterDistribution(dist, current) Then
                            result(boneName) = dist
                        End If
                    Next
                Next
            Catch ex As Exception
                Logger.LogLazy(Function() "[PHYS-COLLAPSE] cloth parse failed: " & ex.ToString())
            End Try
        Next

        For Each injectedBone In injectedUsedByShapes
            Dim dist As Dictionary(Of String, Single) = Nothing
            If result.TryGetValue(injectedBone, dist) Then dist = CollapseToNonInjectedBones(dist)
            If dist Is Nothing OrElse dist.Count = 0 Then dist = BuildAncestorFallbackReplacement(injectedBone)
            If dist.Count > 0 Then result(injectedBone) = dist
        Next

        Return result
    End Function

    Private Shared Function PlanShapeRewrite(shape As Shape_class,
                                             injectedReplacementMap As Dictionary(Of String, Dictionary(Of String, Single)),
                                             allowPaletteExpansion As Boolean,
                                             ByRef report As String) As ShapeRewritePlan
        If shape Is Nothing Then Return Nothing

        Dim context As ShapeAccessContext = Nothing
        If TryResolveShapeContext(shape, context, report) = False Then
            If String.IsNullOrWhiteSpace(report) Then Return Nothing
            Return Nothing
        End If

        Dim plan As New ShapeRewritePlan With {
            .Shape = shape,
            .NifShape = context.NifShape,
            .Geometry = context.Geometry,
            .Skin = context.Skin,
            .AllVertexInfluences = CloneInfluenceSnapshot(context.SourceInfluences)
        }

        Dim palette As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
        For i = 0 To context.BoneNames.Count - 1
            Dim boneName = NormalizeBoneName(context.BoneNames(i))
            If String.IsNullOrWhiteSpace(boneName) Then Continue For
            If palette.ContainsKey(boneName) = False Then palette.Add(boneName, i)
        Next

        Dim pendingPaletteBones As New List(Of String)
        Dim pendingPaletteSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim foundInjectedWeights = False

        For vertexIndex = 0 To context.SourceInfluences.Count - 1
            Dim currentInfluences = context.SourceInfluences(vertexIndex)
            Dim sawInjected = False
            Dim collapsed = CollapseVertexWeights(shape,
                                                  context.BoneNames,
                                                  currentInfluences,
                                                  injectedReplacementMap,
                                                  palette,
                                                  pendingPaletteBones,
                                                  pendingPaletteSet,
                                                  allowPaletteExpansion,
                                                  sawInjected,
                                                  report)
            If collapsed Is Nothing Then Return Nothing
            If sawInjected = False Then Continue For

            foundInjectedWeights = True
            plan.AllVertexInfluences(vertexIndex) = collapsed
            plan.RewrittenVertexIndices.Add(vertexIndex)
        Next

        If foundInjectedWeights = False Then Return Nothing

        plan.MissingPaletteBones.AddRange(pendingPaletteBones)
        Return plan
    End Function

    Private Shared Function ApplyShapeRewritePlan(plan As ShapeRewritePlan, ByRef report As String) As Boolean
        If plan Is Nothing OrElse plan.Shape Is Nothing OrElse plan.NifShape Is Nothing OrElse plan.Geometry Is Nothing Then
            report = "Internal error applying the physics collapse plan."
            Return False
        End If

        If plan.MissingPaletteBones.Count > 0 Then
            For Each boneName In plan.MissingPaletteBones
                If EnsureBaseBoneInSkinPalette(plan.Shape, plan.NifShape, boneName, report) < 0 Then Return False
            Next
        End If

        Dim skinning = BuildShapeSkinningFromInfluences(plan.AllVertexInfluences)
        If plan.SoloLosReescritos Then
            ' Los que no se reescriben quedan como estaban, sin ordenar ni normalizar.
            Dim habia = plan.Geometry.GetSkinning()
            If habia.WeightsPerVertex = skinning.WeightsPerVertex AndAlso habia.VertexCount = skinning.VertexCount Then
                Dim suyos = plan.RewrittenVertexIndices.ToHashSet(), por = skinning.WeightsPerVertex
                For v = 0 To skinning.VertexCount - 1
                    If suyos.Contains(v) Then Continue For
                    Array.Copy(habia.BoneIndices, v * por, skinning.BoneIndices, v * por, por)
                    Array.Copy(habia.BoneWeights, v * por, skinning.BoneWeights, v * por, por)
                Next
            End If
        End If
        skinning.BoneRefIndices = If(plan.Skin?.Bones?.Indices?.Select(Function(i) CInt(i))?.ToArray(),
                                     Array.Empty(Of Integer)())
        plan.Geometry.SetSkinning(skinning)

        plan.NifShape.UpdateBounds()

        If TypeOf plan.Skin Is NiSkinInstance Then
            plan.Shape.ParentSliderSet.NIFContent.UpdateSkinPartitions(plan.NifShape)
        End If

        Return True
    End Function

    ''' <summary>
    ''' Pivots per-vertex influence lists (ordered, normalized, max 4 slots) into the flat
    ''' 4-slot-per-vertex layout that <see cref="IShapeGeometry.SetSkinning"/> expects.
    ''' Empty slots stay (idx=0, weight=0).
    ''' </summary>
    Private Shared Function BuildShapeSkinningFromInfluences(perVertex As List(Of List(Of VertexInfluence))) As ShapeSkinningData
        Const wpv As Integer = 4
        Dim n As Integer = perVertex.Count
        Dim flatIdx(n * wpv - 1) As Byte
        Dim flatWgt(n * wpv - 1) As Half

        For vIdx = 0 To n - 1
            Dim influences = perVertex(vIdx)
            If influences Is Nothing Then Continue For
            Dim baseIdx = vIdx * wpv
            Dim slots = Math.Min(wpv, influences.Count)
            For j = 0 To slots - 1
                ' ⛔ ERA `CByte(... And &HFF)`: exactamente el defecto que NiTriShapeGeometry documenta
                ' haber sacado. Con más de 256 huesos la máscara produce un índice VÁLIDO pero de otro
                ' hueso ⇒ el vértice queda bindeado mal y el archivo sale sin síntoma hasta que se anima.
                ' La ley única está en FO4_Base_Library.BoneInfluencePacker.
                flatIdx(baseIdx + j) = FO4_Base_Library.BoneInfluencePacker.PackPaletteIndex(
                    influences(j).PaletteIndex, "VertexInfluence")
                flatWgt(baseIdx + j) = CType(influences(j).Weight, Half)
            Next
        Next

        Return New ShapeSkinningData With {
            .BoneIndices = flatIdx,
            .BoneWeights = flatWgt,
            .WeightsPerVertex = wpv,
            .VertexCount = n
        }
    End Function

    Private Shared Function CollapseVertexWeights(shape As Shape_class,
                                                  boneNames As List(Of String),
                                                  currentInfluences As List(Of VertexInfluence),
                                                  injectedReplacementMap As Dictionary(Of String, Dictionary(Of String, Single)),
                                                  palette As Dictionary(Of String, Integer),
                                                  pendingPaletteBones As List(Of String),
                                                  pendingPaletteSet As HashSet(Of String),
                                                  allowPaletteExpansion As Boolean,
                                                  ByRef sawInjected As Boolean,
                                                  ByRef report As String) As List(Of VertexInfluence)
        Dim merged As New Dictionary(Of Integer, Single)
        sawInjected = False

        If currentInfluences Is Nothing Then currentInfluences = New List(Of VertexInfluence)()

        ' A vertex with no injected bone has nothing to collapse: it stays as it is, also when all its weight is on a bone with no name.
        If Not WM_RenderExtensions.GateMutantOn("pwc-whole-vertex-aborts") AndAlso Not currentInfluences.Any(Function(i) i.Weight > WeightEpsilon AndAlso (i.PaletteIndex < 0 OrElse i.PaletteIndex >= boneNames.Count OrElse
                                         SkeletonInstance.Default.IsInjectedBone(NormalizeBoneName(boneNames(i.PaletteIndex))))) Then Return currentInfluences

        For Each influence In currentInfluences
            If influence.Weight <= WeightEpsilon Then Continue For

            Dim localIndex = influence.PaletteIndex
            If localIndex < 0 OrElse localIndex >= boneNames.Count Then
                report = $"A vertex in shape '{shape.Target}' references palette index {localIndex}, but the palette only contains {boneNames.Count} bones."
                Return Nothing
            End If

            Dim boneName = NormalizeBoneName(boneNames(localIndex))
            If String.IsNullOrWhiteSpace(boneName) Then Continue For

            If SkeletonInstance.Default.IsInjectedBone(boneName) = False Then
                AddWeight(merged, localIndex, influence.Weight)
                Continue For
            End If

            sawInjected = True

            Dim replacement As Dictionary(Of String, Single) = Nothing
            If injectedReplacementMap.TryGetValue(boneName, replacement) = False OrElse replacement Is Nothing OrElse replacement.Count = 0 Then
                replacement = BuildAncestorFallbackReplacement(boneName)
            End If

            Dim paletteReplacement = ResolveReplacementForPalette(replacement,
                                                                 palette,
                                                                 boneNames.Count,
                                                                 pendingPaletteBones,
                                                                 pendingPaletteSet,
                                                                 allowPaletteExpansion,
                                                                 shape,
                                                                 boneName,
                                                                 report)
            If paletteReplacement Is Nothing Then Return Nothing

            For Each kvp In paletteReplacement
                AddWeight(merged, kvp.Key, influence.Weight * kvp.Value)
            Next
        Next

        If merged.Count = 0 Then
            report = $"The injected weights for shape '{shape.Target}' could not be collapsed into any non-injected bone."
            Return Nothing
        End If

        Dim ordered = ConvertInfluenceMapToOrderedList(merged, 4, True)
        If ordered.Count = 0 Then
            report = $"All replacement weights collapsed to zero for shape '{shape.Target}'."
            Return Nothing
        End If

        Return ordered
    End Function

    Private Shared Function ResolveReplacementForPalette(replacement As Dictionary(Of String, Single),
                                                         palette As Dictionary(Of String, Integer),
                                                         lugares As Integer,
                                                         pendingPaletteBones As List(Of String),
                                                         pendingPaletteSet As HashSet(Of String),
                                                         allowPaletteExpansion As Boolean,
                                                         shape As Shape_class,
                                                         sourceInjectedBone As String,
                                                         ByRef report As String) As Dictionary(Of Integer, Single)
        Dim result As New Dictionary(Of Integer, Single)
        If replacement Is Nothing OrElse replacement.Count = 0 Then
            report = $"No replacement distribution could be built for injected bone '{sourceInjectedBone}'."
            Return Nothing
        End If

        For Each kvp In replacement
            If kvp.Value <= WeightEpsilon Then Continue For

            Dim targetBone = NormalizeBoneName(kvp.Key)
            If String.IsNullOrWhiteSpace(targetBone) Then Continue For

            Dim targetIndex = GetPredictedPaletteIndex(targetBone, palette, lugares, pendingPaletteBones)
            If targetIndex < 0 Then
                If allowPaletteExpansion Then
                    If SkeletonInstance.Default.IsInjectedBone(targetBone) Then targetBone = FindNearestNonInjectedAncestor(targetBone)
                    If String.IsNullOrWhiteSpace(targetBone) OrElse SkeletonInstance.Default.SkeletonDictionary.ContainsKey(targetBone) = False Then
                        report = $"The replacement bone '{kvp.Key}' for injected bone '{sourceInjectedBone}' does not exist in the base skeleton."
                        Return Nothing
                    End If
                    If pendingPaletteSet.Add(targetBone) Then pendingPaletteBones.Add(targetBone)
                    targetIndex = GetPredictedPaletteIndex(targetBone, palette, lugares, pendingPaletteBones)
                Else
                    Dim fallback = FindNearestBoneInSet(targetBone, palette.Keys.Concat(pendingPaletteBones))
                    If String.IsNullOrWhiteSpace(fallback) Then
                        report = $"Shape '{shape.Target}' needs bone '{targetBone}' in the palette, but phase 1 is not allowed to add bones."
                        Return Nothing
                    End If
                    targetIndex = GetPredictedPaletteIndex(fallback, palette, lugares, pendingPaletteBones)
                End If
            End If

            If targetIndex >= lugares AndAlso Not EntraEnLaPaleta(shape, targetIndex + 1) Then
                report = $"Shape '{shape.Target}' would need more than the {EngineSkinLaw.MaxPaletteBones(shape.ParentSliderSet.NIFContent)} bones the game takes per shape."
                Return Nothing
            End If
            If targetIndex < 0 OrElse targetIndex > Byte.MaxValue Then
                report = $"The palette index resolved for bone '{targetBone}' is invalid."
                Return Nothing
            End If

            AddWeight(result, targetIndex, kvp.Value)
        Next

        NormalizeDistribution(result)
        Return result
    End Function

    Private Shared Function EnsureBaseBoneInSkinPalette(shape As Shape_class, nifShape As INiShape, boneName As String, ByRef report As String) As Integer
        boneName = NormalizeBoneName(boneName)
        If String.IsNullOrWhiteSpace(boneName) Then
            report = "A blank bone name cannot be added to the skin palette."
            Return -1
        End If
        Dim existingBoneNames = GetShapeBoneNames(shape, nifShape)
        Dim existingPaletteIndex = existingBoneNames.FindIndex(Function(name) String.Equals(NormalizeBoneName(name), boneName, StringComparison.OrdinalIgnoreCase))
        If existingPaletteIndex >= 0 Then Return existingPaletteIndex

        Dim skin = ResolveSkin(shape, nifShape)
        If skin Is Nothing Then
            report = $"Shape '{shape.Target}' has no skin container to expand."
            Return -1
        End If

        ' pre-S7 paso 10 (F1-3, rv-36 B1): EnsureBaseBoneNodeExistsInNif climbs the base skeleton by GetParentNodeSkeleton (the engine's parent,
        ' NifLinkLaw); ONE Link of the skeleton for the whole climb (rv-37: never one per step)
        Dim boneBlockIndex As Integer
        Using NifStaticState.Ambito(SkeletonInstance.Default.Skeleton)
            boneBlockIndex = EnsureBaseBoneNodeExistsInNif(shape.ParentSliderSet, boneName, report)
        End Using
        If boneBlockIndex < 0 Then Return -1

        If skin.Bones Is Nothing Then skin.Bones = New NiBlockPtrArray(Of NiNode)
        skin.Bones.AddBlockRef(boneBlockIndex)
        skin.NumBones = CUInt(skin.Bones.Count)

        If TypeOf skin Is BSSkin_Instance Then
            Dim typedSkin = DirectCast(skin, BSSkin_Instance)
            Dim boneData = TryCast(shape.ParentSliderSet.NIFContent.Blocks(typedSkin.Data.Index), BSSkin_BoneData)
            If boneData Is Nothing Then
                report = $"Shape '{shape.Target}' has no BSSkin_BoneData block."
                Return -1
            End If

            If boneData.BoneList Is Nothing Then boneData.BoneList = New List(Of BSSkinBoneTrans)()
            boneData.BoneList.Add(BuildBsSkinBoneTransForAddedBaseBone(shape, nifShape, boneName))
            boneData.NumBones = CUInt(boneData.BoneList.Count)
            Return skin.Bones.Count - 1
        End If

        If TypeOf skin Is NiSkinInstance Then
            Dim typedSkin = DirectCast(skin, NiSkinInstance)
            Dim skinData = TryCast(shape.ParentSliderSet.NIFContent.Blocks(typedSkin.Data.Index), NiSkinData)
            If skinData Is Nothing Then
                report = $"Shape '{shape.Target}' has no NiSkinData block."
                Return -1
            End If

            If skinData.BoneList Is Nothing Then skinData.BoneList = New List(Of BoneData)()
            skinData.BoneList.Add(BuildNiSkinBoneDataForAddedBaseBone(shape, nifShape, boneName))
            skinData.NumBones = CUInt(skinData.BoneList.Count)
            skinData.HasVertexWeights = True
            Return skin.Bones.Count - 1
        End If

        report = $"Palette expansion before removing physics is not implemented for skin type '{skin.GetType().Name}'."
        Return -1
    End Function

    Private Shared Function EnsureBaseBoneNodeExistsInNif(slider As SliderSet_Class, boneName As String, ByRef report As String) As Integer
        boneName = NormalizeBoneName(boneName)

        Dim existing = slider.NIFContent.FindBlockByName(Of NiNode)(boneName)
        Dim existingIndex As Integer
        If existing IsNot Nothing AndAlso slider.NIFContent.GetBlockIndex(existing, existingIndex) Then Return existingIndex

        If SkeletonInstance.Default.Skeleton Is Nothing Then
            report = $"The base skeleton is not loaded, so bone '{boneName}' cannot be cloned."
            Return -1
        End If

        Dim sourceNode = SkeletonInstance.Default.Skeleton.FindBlockByName(Of NiNode)(boneName)
        If sourceNode Is Nothing Then
            report = $"Bone '{boneName}' does not exist in the base skeleton."
            Return -1
        End If

        Dim rootNode = slider.NIFContent.GetRootNode()
        If rootNode Is Nothing Then
            report = "The current NIF has no root node."
            Return -1
        End If

        Dim parentNode As NiNode = rootNode
        Dim sourceParent = SkeletonInstance.Default.GetParentNodeSkeleton(boneName)
        If sourceParent IsNot Nothing Then
            Dim parentIndex = EnsureBaseBoneNodeExistsInNif(slider, sourceParent.Name.String, report)
            If parentIndex < 0 Then Return -1
            parentNode = TryCast(slider.NIFContent.Blocks(parentIndex), NiNode)
            If parentNode Is Nothing Then parentNode = rootNode
        End If

        Dim clonedIndex = slider.NIFContent.CloneNamedNode(boneName, SkeletonInstance.Default.Skeleton)
        If clonedIndex < 0 Then
            report = $"Bone '{boneName}' could not be cloned into the current NIF."
            Return -1
        End If

        If parentNode.Children Is Nothing Then parentNode.Children = New NiBlockRefArray(Of NiAVObject)
        parentNode.Children.AddBlockRef(clonedIndex)
        Return clonedIndex
    End Function

    Private Shared Function BuildBsSkinBoneTransForAddedBaseBone(shape As Shape_class, nifShape As INiShape, boneName As String) As BSSkinBoneTrans
        Dim templateSphere As New NiBound()
        Dim existingNames As New List(Of String)
        Dim existingTrans As New List(Of Transform_Class)
        Dim skin = TryCast(ResolveSkin(shape, nifShape), BSSkin_Instance)
        If skin IsNot Nothing Then
            Dim existingBoneData = TryCast(shape.ParentSliderSet.NIFContent.Blocks(skin.Data.Index), BSSkin_BoneData)
            If existingBoneData IsNot Nothing AndAlso existingBoneData.BoneList IsNot Nothing AndAlso existingBoneData.BoneList.Count > 0 Then
                templateSphere = existingBoneData.BoneList(0).BoundingSphere
                ' Build parallel arrays of bone names and their stored skin transforms for ancestor lookup.
                Dim boneIndices = skin.Bones.Indices.ToList()
                For i = 0 To Math.Min(boneIndices.Count, existingBoneData.BoneList.Count) - 1
                    Dim node = NodoDelLugar(shape, boneIndices(i))
                    If node?.Name Is Nothing Then Continue For
                    Dim bt = existingBoneData.BoneList(i)
                    existingNames.Add(node.Name.String)
                    existingTrans.Add(New Transform_Class With {.Translation = bt.Translation, .Rotation = bt.Rotation, .Scale = bt.Scale})
                Next
            End If
        End If

        Dim localSkin = BuildLocalSkinTransformForAddedBaseBone(shape.ParentSliderSet.NIFContent, boneName, existingNames, existingTrans)
        Return New BSSkinBoneTrans With {
            .BoundingSphere = templateSphere,
            .Rotation = localSkin.Rotation,
            .Translation = localSkin.Translation,
            .Scale = localSkin.Scale
        }
    End Function

    Private Shared Function BuildNiSkinBoneDataForAddedBaseBone(shape As Shape_class, nifShape As INiShape, boneName As String) As BoneData
        Dim templateSphere As New NiBound()
        Dim existingNames As New List(Of String)
        Dim existingTrans As New List(Of Transform_Class)
        Dim skin = TryCast(ResolveSkin(shape, nifShape), NiSkinInstance)
        If skin IsNot Nothing Then
            Dim existingSkinData = TryCast(shape.ParentSliderSet.NIFContent.Blocks(skin.Data.Index), NiSkinData)
            If existingSkinData IsNot Nothing AndAlso existingSkinData.BoneList IsNot Nothing AndAlso existingSkinData.BoneList.Count > 0 Then
                templateSphere = existingSkinData.BoneList(0).BoundingSphere
                Dim boneIndices = skin.Bones.Indices.ToList()
                For i = 0 To Math.Min(boneIndices.Count, existingSkinData.BoneList.Count) - 1
                    Dim node = NodoDelLugar(shape, boneIndices(i))
                    If node?.Name Is Nothing Then Continue For
                    Dim st = existingSkinData.BoneList(i).SkinTransform
                    existingNames.Add(node.Name.String)
                    existingTrans.Add(New Transform_Class With {.Translation = st.Translation, .Rotation = st.Rotation, .Scale = st.Scale})
                Next
            End If
        End If

        Dim localSkin = BuildLocalSkinTransformForAddedBaseBone(shape.ParentSliderSet.NIFContent, boneName, existingNames, existingTrans)
        Return New BoneData With {
            .BoundingSphere = templateSphere,
            .SkinTransform = New NiTransform With {
                .Rotation = localSkin.Rotation,
                .Translation = localSkin.Translation,
                .Scale = localSkin.Scale
            },
            .VertexWeights = New List(Of BoneVertData)(),
            .NumVertices = 0
        }
    End Function

    ''' <summary>
    ''' Computes the SkinTransform for a bone being added to a shape's palette such that the
    ''' resulting matsBind (= bindT_skel ∘ stored_localT, the same formula the render uses in
    ''' SkinningHelper.vb) lands in the SAME shape-coordinate frame as the existing palette
    ''' bones — so the new bone composes with vertex_local consistently with the rest.
    '''
    ''' Math:
    '''   render: matsBind_X = bindT_X ∘ stored_X
    '''   we want matsBind_new = matsBind_anchor (an existing palette entry)
    '''   ⇒ stored_new = inv(bindT_new) ∘ (bindT_anchor ∘ stored_anchor)
    ''' </summary>
    Private Shared Function BuildLocalSkinTransformForAddedBaseBone(nif As Nifcontent_Class_Manolo,
                                                                    boneName As String,
                                                                    existingPaletteBoneNames As List(Of String),
                                                                    existingPaletteBoneTrans As List(Of Transform_Class)) As Transform_Class
        Dim bindNew = BindDe(nif, boneName)
        If bindNew Is Nothing Then Return New Transform_Class()

        ' Pick the first palette entry whose bone is in the skeleton dictionary as the anchor; with none in it, the first the NIF has.
        Dim anchorIdx = existingPaletteBoneNames.FindIndex(Function(n) SkeletonInstance.Default.SkeletonDictionary.ContainsKey(n))
        If anchorIdx < 0 Then anchorIdx = existingPaletteBoneNames.FindIndex(Function(n) BindDe(nif, n) IsNot Nothing)
        If anchorIdx < 0 Then Return New Transform_Class()
        Dim anchorBind = BindDe(nif, existingPaletteBoneNames(anchorIdx))

        ' matsBind_anchor = bindT_anchor ∘ stored_anchor (the matrix the renderer computes for the anchor).
        ' We want matsBind_new = matsBind_anchor so the new bone composes vertices into the same
        ' shape-coordinate frame ⇒ stored_new = inv(bindT_new) ∘ matsBind_anchor.
        ' pre-S7 paso 14c (F1-6, C3; propuesta §2.4 role (f)): the product by the skeleton's game's operator* (Transform_Class.ComposeDelMotor,
        ' as the skeleton's chains, SkinningHelper.MovedBoneWorld); the solve below (an inverse, role (e)) stays the app's algebra
        Dim matsBindAnchor = anchorBind.ComposeDelMotor(existingPaletteBoneTrans(anchorIdx), SkeletonInstance.Default.JuegoDelEsqueleto)
#If DEBUG Then
        ' EspacioDeShapeGate [pwc-bind]'s directed mutant: the app's ComposeTransforms in place of the engine's product (before paso 14c)
        If WM_RenderExtensions.GateMutantOn("pwc-app-product") Then matsBindAnchor = anchorBind.ComposeTransforms(existingPaletteBoneTrans(anchorIdx))
#End If
        Return bindNew.Inverse.ComposeTransforms(matsBindAnchor)
    End Function

    ''' <summary>The bind world the render takes for that bone of <paramref name="nif"/>; Nothing: it has no node of that name.</summary>
    Private Shared Function BindDe(nif As Nifcontent_Class_Manolo, hueso As String) As Transform_Class
        Dim nodo = nif.FindBlockByName(Of NiNode)(hueso)
        Return If(nodo Is Nothing, Nothing, SkeletonInstance.Default.MundoDeReposo(nodo, nif))
    End Function

    Private Shared Function TryResolveShapeContext(shape As Shape_class, ByRef context As ShapeAccessContext, ByRef report As String) As Boolean
        context = Nothing
        If shape Is Nothing OrElse shape.ParentSliderSet Is Nothing OrElse shape.ParentSliderSet.NIFContent Is Nothing Then Return False

        Dim nifShape = shape.RelatedNifShape
        If nifShape Is Nothing Then Return False

        Dim skin = ResolveSkin(shape, nifShape)
        If skin Is Nothing Then Return False

        Dim boneNames = GetShapeBoneNames(shape, nifShape)
        If boneNames.Count = 0 Then Return False

        Dim geom = shape.IR_Geometry
        If geom Is Nothing Then Return False

        Dim sourceInfluences = BuildInfluenceSnapshotFromGeometry(geom)
        If sourceInfluences Is Nothing OrElse sourceInfluences.Count = 0 Then Return False

        context = New ShapeAccessContext With {
            .NifShape = nifShape,
            .Geometry = geom,
            .Skin = skin,
            .BoneNames = boneNames,
            .SourceInfluences = sourceInfluences
        }
        Return True
    End Function
    Private Shared Function BuildInfluenceSnapshotFromGeometry(geom As IShapeGeometry) As List(Of List(Of VertexInfluence))
        If geom Is Nothing Then Return Nothing

        ' One bulk read via IShapeGeometry — covers BSTriShape (inline BSVertexData) and
        ' NiTriShape family (NiSkinPartition or NiSkinData fallback) uniformly.
        Dim skin = geom.GetSkinning()
        If skin.VertexCount <= 0 Then Return Nothing

        Dim wpv = skin.WeightsPerVertex
        Dim flatIdx = skin.BoneIndices
        Dim flatWgt = skin.BoneWeights
        Dim snapshot As New List(Of List(Of VertexInfluence))(skin.VertexCount)
        For vertexIndex = 0 To skin.VertexCount - 1
            Dim merged As New Dictionary(Of Integer, Single)
            Dim baseIdx = vertexIndex * wpv
            For i = 0 To wpv - 1
                AddWeight(merged, CInt(flatIdx(baseIdx + i)), CSng(flatWgt(baseIdx + i)))
            Next
            snapshot.Add(ConvertInfluenceMapToOrderedList(merged, 4, True))
        Next

        Return snapshot
    End Function

    Private Shared Function ResolveSkin(shape As Shape_class, nifShape As INiShape) As INiSkin
        If shape Is Nothing OrElse nifShape Is Nothing OrElse shape.ParentSliderSet Is Nothing OrElse shape.ParentSliderSet.NIFContent Is Nothing Then Return Nothing
        If nifShape.SkinInstanceRef Is Nothing OrElse nifShape.SkinInstanceRef.Index < 0 Then Return Nothing
        Return TryCast(shape.ParentSliderSet.NIFContent.GetBlock(nifShape.SkinInstanceRef), INiSkin)   ' a link to no block of the file: no skin, not an exception
    End Function

    ''' <summary>The game takes a shape with that many bones.</summary>
    Private Shared Function EntraEnLaPaleta(shape As Shape_class, huesos As Integer) As Boolean
        ' WmMismaEscenaGate --layering [palette-limit]'s mutant: what the index's byte can name.
        If WM_RenderExtensions.GateMutantOn("pwc-palette-byte") Then Return huesos <= Byte.MaxValue + 1
        Return EngineSkinLaw.PaletteFits(shape.ParentSliderSet.NIFContent, huesos)
    End Function

    ''' <summary>The bone a place of the palette names; Nothing: its link is -1, past the file, or to a block that is not a node.</summary>
    Private Shared Function NodoDelLugar(shape As Shape_class, enlace As Integer) As NiNode
        Dim bloques = shape.ParentSliderSet.NIFContent.Blocks
#If DEBUG Then
        ' WmMismaEscenaGate --layering [palette-gap]'s mutant: the link read without looking at where it goes (the package's Build...ForAddedBaseBone threw on a -1).
        If WM_RenderExtensions.GateMutantOn("pwc-link-unchecked") Then Return TryCast(bloques(enlace), NiNode)
#End If
        Return If(enlace >= 0 AndAlso enlace < bloques.Count, TryCast(bloques(enlace), NiNode), Nothing)
    End Function

    Private Shared Function GetShapeBoneNames(shape As Shape_class, Optional nifShape As INiShape = Nothing) As List(Of String)
        Dim boneNames As New List(Of String)
        If shape Is Nothing OrElse shape.ParentSliderSet Is Nothing OrElse shape.ParentSliderSet.NIFContent Is Nothing Then Return boneNames

        If nifShape Is Nothing Then nifShape = shape.RelatedNifShape
        Dim skin = ResolveSkin(shape, nifShape)
        If skin Is Nothing OrElse skin.Bones Is Nothing Then Return boneNames

        For Each boneIndex In skin.Bones.Indices
            ' A place that names no bone keeps its place: the position in this list IS the palette index.
            Dim node = NodoDelLugar(shape, boneIndex)
#If DEBUG Then
            ' WmMismaEscenaGate --layering [palette-gap]'s mutant: a place with no named bone is left out of the list, as before 28-dec-2026.
            If WM_RenderExtensions.GateMutantOn("pwc-names-skip") AndAlso node?.Name?.String Is Nothing Then Continue For
#End If
            boneNames.Add(If(node?.Name?.String, ""))
        Next

        Return boneNames
    End Function

    Private Shared Function BuildObjectSpaceSkinVertexDistributions(skin As HclObjectSpaceSkinPNOperatorGraph_Class) As Dictionary(Of Integer, Dictionary(Of String, Single))
        Dim result As New Dictionary(Of Integer, Dictionary(Of String, Single))
        If skin Is Nothing Then Return result

        For Each entry In skin.Vertices
            If entry Is Nothing Then Continue For
            If entry.VertexIndex = UShort.MaxValue Then Continue For

            Dim lane = entry
            Dim dist = BuildDistributionFromLane(skin, lane)
            If dist.Count = 0 Then Continue For

            Dim vertexIndex = CInt(entry.VertexIndex)

            Dim value As Dictionary(Of String, Single) = Nothing

            If result.TryGetValue(vertexIndex, value) Then
                result(vertexIndex) = MergeBoneDistributions(value, dist)
            Else
                result(vertexIndex) = dist
            End If
        Next

        Return result
    End Function

    Private Shared Function BuildDistributionFromLane(skin As HclObjectSpaceSkinPNOperatorGraph_Class, lane As HclSkinVertice_Class) As Dictionary(Of String, Single)
        Dim result As New Dictionary(Of String, Single)(StringComparer.OrdinalIgnoreCase)
        If skin Is Nothing OrElse lane Is Nothing Then Return result

        Dim limit = Math.Min(lane.TransformIndices.Count, lane.WeightBytes.Count) - 1
        For i = 0 To limit
            Dim weight = CSng(lane.WeightBytes(i))
            If weight <= 0.0F Then Continue For

            Dim boneName = ""
            If i < lane.ResolvedBoneNames.Count Then boneName = NormalizeBoneName(lane.ResolvedBoneNames(i))
            If String.IsNullOrWhiteSpace(boneName) Then
                Dim transformIndex = CInt(lane.TransformIndices(i))
                If transformIndex >= 0 AndAlso transformIndex < skin.ResolvedBoneNames.Count Then boneName = NormalizeBoneName(skin.ResolvedBoneNames(transformIndex))
            End If

            If String.IsNullOrWhiteSpace(boneName) OrElse boneName.StartsWith("#", StringComparison.Ordinal) Then Continue For
            AddWeight(result, boneName, weight)
        Next

        NormalizeDistribution(result)
        Return result
    End Function
    Private Shared Function BuildReplacementFromTriangleMapping(mapping As HclSimpleMeshBoneDeformMapping_Class,
                                                                vertexDistributions As Dictionary(Of Integer, Dictionary(Of String, Single))) As Dictionary(Of String, Single)
        Dim result As New Dictionary(Of String, Single)(StringComparer.OrdinalIgnoreCase)
        If mapping?.ResolvedTriangle Is Nothing OrElse vertexDistributions Is Nothing Then Return result

        Dim triangle = mapping.ResolvedTriangle
        Dim vertices = {CInt(triangle.Value0), CInt(triangle.Value1), CInt(triangle.Value2)}
        Dim matched = 0

        For Each vertexIndex In vertices
            Dim dist As Dictionary(Of String, Single) = Nothing
            If vertexDistributions.TryGetValue(vertexIndex, dist) = False Then Continue For
            matched += 1
            For Each kvp In dist
                AddWeight(result, kvp.Key, kvp.Value)
            Next
        Next

        If matched > 0 Then
            Dim scale = 1.0F / matched
            For Each key In result.Keys.ToList()
                result(key) *= scale
            Next
        End If

        NormalizeDistribution(result)
        Return result
    End Function

    Private Shared Function CollapseToNonInjectedBones(source As Dictionary(Of String, Single)) As Dictionary(Of String, Single)
        Dim result As New Dictionary(Of String, Single)(StringComparer.OrdinalIgnoreCase)
        If source Is Nothing Then Return result

        For Each kvp In source
            If kvp.Value <= WeightEpsilon Then Continue For
            Dim targetBone = NormalizeBoneName(kvp.Key)
            If String.IsNullOrWhiteSpace(targetBone) Then Continue For
            If SkeletonInstance.Default.IsInjectedBone(targetBone) Then targetBone = FindNearestNonInjectedAncestor(targetBone)
            If String.IsNullOrWhiteSpace(targetBone) Then Continue For
            AddWeight(result, targetBone, kvp.Value)
        Next

        NormalizeDistribution(result)
        Return result
    End Function

    Private Shared Function BuildAncestorFallbackReplacement(sourceBone As String) As Dictionary(Of String, Single)
        Dim result As New Dictionary(Of String, Single)(StringComparer.OrdinalIgnoreCase)
        Dim ancestor = FindNearestNonInjectedAncestor(sourceBone)
        If String.IsNullOrWhiteSpace(ancestor) = False Then result(ancestor) = 1.0F
        Return result
    End Function

    Private Shared Function FindNearestNonInjectedAncestor(boneName As String) As String
        boneName = NormalizeBoneName(boneName)
        If String.IsNullOrWhiteSpace(boneName) Then Return ""

        Dim current As HierarchiBone_class = Nothing
        If SkeletonInstance.Default.SkeletonDictionary.TryGetValue(boneName, current) = False Then Return ""

        While current IsNot Nothing
            If SkeletonInstance.Default.IsInjectedBone(current.BoneName) = False Then Return current.BoneName
            current = current.Parent
        End While

        Return ""
    End Function

    Private Shared Function FindNearestBoneInSet(boneName As String, candidateBones As IEnumerable(Of String)) As String
        Dim candidateSet As New HashSet(Of String)(candidateBones.Where(Function(name) String.IsNullOrWhiteSpace(name) = False), StringComparer.OrdinalIgnoreCase)
        If candidateSet.Count = 0 Then Return ""

        boneName = NormalizeBoneName(boneName)
        If String.IsNullOrWhiteSpace(boneName) Then Return ""
        If candidateSet.Contains(boneName) Then Return boneName

        Dim current As HierarchiBone_class = Nothing
        If SkeletonInstance.Default.SkeletonDictionary.TryGetValue(boneName, current) = False Then Return ""

        current = current.Parent
        While current IsNot Nothing
            If SkeletonInstance.Default.IsInjectedBone(current.BoneName) = False AndAlso candidateSet.Contains(current.BoneName) Then Return current.BoneName
            current = current.Parent
        End While

        Return ""
    End Function

    ''' <param name="lugares">Cuantos lugares tiene hoy la paleta, tambien los sin nombre o repetidos, que <paramref name="palette"/> no trae: los agregados van despues.</param>
    Private Shared Function GetPredictedPaletteIndex(boneName As String,
                                                     palette As Dictionary(Of String, Integer),
                                                     lugares As Integer,
                                                     pendingPaletteBones As List(Of String)) As Integer
        Dim direct As Integer
        If palette.TryGetValue(boneName, direct) Then Return direct

        For i = 0 To pendingPaletteBones.Count - 1
            If String.Equals(pendingPaletteBones(i), boneName, StringComparison.OrdinalIgnoreCase) Then Return If(WM_RenderExtensions.GateMutantOn("pwc-palette-count"), palette.Count, lugares) + i
        Next

        Return -1
    End Function

    Private Shared Function MergeBoneDistributions(left As Dictionary(Of String, Single), right As Dictionary(Of String, Single)) As Dictionary(Of String, Single)
        Dim result As New Dictionary(Of String, Single)(StringComparer.OrdinalIgnoreCase)
        If left IsNot Nothing Then
            For Each kvp In left
                AddWeight(result, kvp.Key, kvp.Value)
            Next
        End If
        If right IsNot Nothing Then
            For Each kvp In right
                AddWeight(result, kvp.Key, kvp.Value)
            Next
        End If
        NormalizeDistribution(result)
        Return result
    End Function

    Private Shared Function IsBetterDistribution(candidate As Dictionary(Of String, Single), current As Dictionary(Of String, Single)) As Boolean
        If candidate Is Nothing OrElse candidate.Count = 0 Then Return False
        If current Is Nothing OrElse current.Count = 0 Then Return True
        If candidate.Count <> current.Count Then Return candidate.Count > current.Count
        Return candidate.Values.Sum() > current.Values.Sum()
    End Function

    Private Shared Function ConvertInfluenceMapToOrderedList(source As Dictionary(Of Integer, Single),
                                                             maxInfluences As Integer,
                                                             normalize As Boolean) As List(Of VertexInfluence)
        Dim result As New List(Of VertexInfluence)()
        If source Is Nothing OrElse source.Count = 0 Then Return result

        ' ⛔ EL ORDEN LO DECIDE `BoneInfluencePacker.CompararInfluencias`, NO UN LINQ ACÁ.
        ' Esto era `OrderByDescending(value).ThenBy(key)`: conductualmente idéntico al comparador canónico,
        ' pero es una SEGUNDA EXPRESIÓN de la misma ley, no una llamada — y el doc de BoneInfluencePacker
        ' afirma que el sitio es único. Coincidía hoy y nada garantizaba que siguiera coincidiendo: es
        ' exactamente la forma en que las dos copias del empaquetado divergieron en primer lugar.
        Dim entries = source.Where(Function(kvp) kvp.Value > WeightEpsilon).ToList()
        entries.Sort(Function(a, b) FO4_Base_Library.BoneInfluencePacker.CompararInfluencias(a.Value, a.Key, b.Value, b.Key))

        If maxInfluences > 0 AndAlso entries.Count > maxInfluences Then
            entries = entries.Take(maxInfluences).ToList()
        End If

        If entries.Count = 0 Then Return result

        Dim total = entries.Sum(Function(kvp) kvp.Value)
        If total <= WeightEpsilon Then Return result

        For Each kvp In entries
            Dim weight = kvp.Value
            If normalize Then weight = weight / total
            result.Add(New VertexInfluence With {
                .PaletteIndex = kvp.Key,
                .Weight = weight
            })
        Next

        Return result
    End Function
    Private Shared Function CloneInfluenceSnapshot(source As List(Of List(Of VertexInfluence))) As List(Of List(Of VertexInfluence))
        Dim clone As New List(Of List(Of VertexInfluence))
        If source Is Nothing Then Return clone

        For Each influences In source
            If influences Is Nothing Then
                clone.Add(New List(Of VertexInfluence)())
            Else
                clone.Add(influences.Select(Function(entry) New VertexInfluence With {
                    .PaletteIndex = entry.PaletteIndex,
                    .Weight = entry.Weight
                }).ToList())
            End If
        Next

        Return clone
    End Function

    Private Shared Sub AddWeight(target As Dictionary(Of String, Single), boneName As String, weight As Single)
        If weight <= 0.0F OrElse String.IsNullOrWhiteSpace(boneName) Then Exit Sub
        If target.ContainsKey(boneName) Then
            target(boneName) += weight
        Else
            target.Add(boneName, weight)
        End If
    End Sub

    Private Shared Sub AddWeight(target As Dictionary(Of Integer, Single), paletteIndex As Integer, weight As Single)
        If weight <= 0.0F OrElse paletteIndex < 0 Then Exit Sub
        If target.ContainsKey(paletteIndex) Then
            target(paletteIndex) += weight
        Else
            target.Add(paletteIndex, weight)
        End If
    End Sub

    Private Shared Sub NormalizeDistribution(target As Dictionary(Of String, Single))
        If target Is Nothing OrElse target.Count = 0 Then Exit Sub
        Dim total = target.Values.Sum()
        If total <= WeightEpsilon Then
            target.Clear()
            Exit Sub
        End If

        For Each key In target.Keys.ToList()
            target(key) = target(key) / total
        Next
    End Sub

    Private Shared Sub NormalizeDistribution(target As Dictionary(Of Integer, Single))
        If target Is Nothing OrElse target.Count = 0 Then Exit Sub
        Dim total = target.Values.Sum()
        If total <= WeightEpsilon Then
            target.Clear()
            Exit Sub
        End If

        For Each key In target.Keys.ToList()
            target(key) = target(key) / total
        Next
    End Sub

    Private Shared Function NormalizeBoneName(name As String) As String
        If String.IsNullOrWhiteSpace(name) Then Return ""
        Return name.Trim()
    End Function

    Private NotInheritable Class ShapeAccessContext
        Public Property NifShape As INiShape
        Public Property Geometry As IShapeGeometry
        Public Property Skin As INiSkin
        Public Property BoneNames As List(Of String)
        Public Property SourceInfluences As List(Of List(Of VertexInfluence))
    End Class

    Private NotInheritable Class ShapeRewritePlan
        Public Property Shape As Shape_class
        Public Property NifShape As INiShape
        Public Property Geometry As IShapeGeometry
        Public Property Skin As INiSkin
        Public Property AllVertexInfluences As List(Of List(Of VertexInfluence))
        Public ReadOnly Property MissingPaletteBones As New List(Of String)
        Public ReadOnly Property RewrittenVertexIndices As New List(Of Integer)
        ''' <summary>Only those are written: the others keep the bytes they had.</summary>
        Public Property SoloLosReescritos As Boolean
    End Class

    Private Structure VertexInfluence
        Public Property PaletteIndex As Integer
        Public Property Weight As Single
    End Structure
End Class

