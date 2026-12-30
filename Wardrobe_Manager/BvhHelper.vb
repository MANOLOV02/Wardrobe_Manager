' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics

''' <summary>
''' Shared BVH infrastructure used by ClothSurface and ConformHelper.
''' Defines the AABB structure, BvhNode class, and the generic BuildBvh function.
''' Members are accessible without module prefix throughout the assembly.
''' </summary>
Friend Module BvhHelper

    ''' <summary>Below this many elements a half is built in the same thread: handing it over costs more than it saves. It does not change the tree.</summary>
    Friend Const ParallelFrom As Integer = 1024

    Friend Structure AABB
        Public Min As Vector3
        Public Max As Vector3

        Public Shared Function FromTriangle(v0 As Vector3, v1 As Vector3, v2 As Vector3) As AABB
            Return New AABB With {
                .Min = Vector3.ComponentMin(v0, Vector3.ComponentMin(v1, v2)),
                .Max = Vector3.ComponentMax(v0, Vector3.ComponentMax(v1, v2))
            }
        End Function

        Public Shared Function Merge(a As AABB, b As AABB) As AABB
            Return New AABB With {
                .Min = Vector3.ComponentMin(a.Min, b.Min),
                .Max = Vector3.ComponentMax(a.Max, b.Max)
            }
        End Function

        Public ReadOnly Property Center As Vector3
            Get
                Return (Min + Max) * 0.5F
            End Get
        End Property

        ''' <summary>Min squared distance from point p to this AABB. Returns 0 if p is inside.</summary>
        Public Function MinSqDist(p As Vector3) As Single
            Dim dx = Math.Max(0F, Math.Max(Min.X - p.X, p.X - Max.X))
            Dim dy = Math.Max(0F, Math.Max(Min.Y - p.Y, p.Y - Max.Y))
            Dim dz = Math.Max(0F, Math.Max(Min.Z - p.Z, p.Z - Max.Z))
            Return dx * dx + dy * dy + dz * dz
        End Function
    End Structure

    Friend Class BvhNode
        Public Bounds As AABB
        Public Left As BvhNode = Nothing
        Public Right As BvhNode = Nothing
        Public LeafIndices As Integer() = Nothing

        Public ReadOnly Property IsLeaf As Boolean
            Get
                Return LeafIndices IsNot Nothing
            End Get
        End Property
    End Class

    ''' <summary>
    ''' Builds a median-split BVH from pre-computed per-element bounds and centroids.
    ''' <paramref name="bounds"/> and <paramref name="centroids"/> must have the same length.
    ''' <paramref name="indices"/> is sorted in-place; the sub-range [offset, offset+count) is partitioned at each level.
    ''' Leaf LeafIndices store original element indices (same indexing as bounds/centroids).
    ''' </summary>
    Friend Function BuildBvh(bounds As AABB(), centroids As Vector3(),
                              indices() As Integer, offset As Integer, count As Integer, depth As Integer) As BvhNode
        Dim node As New BvhNode
        Dim b = bounds(indices(offset))
        For i = 1 To count - 1
            b = AABB.Merge(b, bounds(indices(offset + i)))
        Next
        node.Bounds = b

        If count <= 8 OrElse depth >= 24 Then
            Dim leaf(count - 1) As Integer
            Array.Copy(indices, offset, leaf, 0, count)
            node.LeafIndices = leaf
            Return node
        End If

        Dim ext = b.Max - b.Min
        Dim axis = 0
        If ext.Y > ext.X Then axis = 1
        If ext.Z > If(axis = 0, ext.X, ext.Y) Then axis = 2

        Array.Sort(indices, offset, count, Comparer(Of Integer).Create(Function(a, ab) centroids(a)(axis).CompareTo(centroids(ab)(axis))))

        Dim mid = count \ 2
        ' Each half sorts its own range only: the tree is the same, built by one thread or by several.
        If count > ParallelFrom Then
            Threading.Tasks.Parallel.Invoke(Sub() node.Left = BuildBvh(bounds, centroids, indices, offset, mid, depth + 1),
                                            Sub() node.Right = BuildBvh(bounds, centroids, indices, offset + mid, count - mid, depth + 1))
        Else
            node.Left = BuildBvh(bounds, centroids, indices, offset, mid, depth + 1)
            node.Right = BuildBvh(bounds, centroids, indices, offset + mid, count - mid, depth + 1)
        End If
        Return node
    End Function

    ''' <summary>
    ''' The element of the tree nearest to <paramref name="p"/>: the closer child first, and whatever cannot beat the best so far is skipped.
    ''' <paramref name="sqDist"/> gives the squared distance to one element; Single.MaxValue = it does not count.
    ''' </summary>
    ''' <param name="bestSq">In: how far to look (squared, exclusive). Out: the squared distance found.</param>
    ''' <param name="best">The element found; untouched when there is none.</param>
    Friend Sub Nearest(node As BvhNode, p As Vector3, sqDist As Func(Of Integer, Single), ByRef bestSq As Single, ByRef best As Integer)
        If node.Bounds.MinSqDist(p) >= bestSq Then Return
        If node.IsLeaf Then
            For Each i In node.LeafIndices
                Dim sq = sqDist(i)
                ' Not (<), and not >=: a degenerate triangle gives NaN, and NaN is nearer than nothing.
                If Not (sq < bestSq) Then Continue For
                bestSq = sq
                best = i
            Next
        ElseIf node.Left.Bounds.MinSqDist(p) <= node.Right.Bounds.MinSqDist(p) Then
            Nearest(node.Left, p, sqDist, bestSq, best)
            Nearest(node.Right, p, sqDist, bestSq, best)
        Else
            Nearest(node.Right, p, sqDist, bestSq, best)
            Nearest(node.Left, p, sqDist, bestSq, best)
        End If
    End Sub

End Module
