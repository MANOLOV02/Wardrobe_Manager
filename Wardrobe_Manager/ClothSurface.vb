' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics

''' <summary>Los triangulos de varias prendas para preguntarles dos cosas: cual es su punto mas cercano, y si un tramo recto cruza su tela.</summary>
Friend NotInheritable Class ClothSurface

    Private Structure Cara
        Public Malla As LayerMesh
        Public T As Integer
        Public I0, I1, I2 As Integer
        Public V0, V1, V2 As Vector3
        ''' <summary>Para donde mira.</summary>
        Public N As Vector3
        ''' <summary>Tapa del todo en cualquier punto.</summary>
        Public Opaca As Boolean
    End Structure

    ''' <summary>Un nodo del arbol, en el orden en que se recorre: despues de cada uno, su rama derecha entera y despues la izquierda.</summary>
    Private Structure Nodo
        Public Caja As AABB
        ''' <summary>Las caras de una hoja; Nothing = tiene ramas.</summary>
        Public Hojas As Integer()
        ''' <summary>El que sigue si este no interesa.</summary>
        Public Sigue As Integer
    End Structure

    ''' <summary>Donde un tramo cruza una cara: a que distancia, y con que pesos de sus tres vertices.</summary>
    Public Structure Cruce
        Public Malla As LayerMesh, T As Integer, Dist As Single, W As Vector3
    End Structure

    Private ReadOnly _caras As Cara()
    ''' <summary>El arbol de todas, para el punto mas cercano; <see cref="_todas"/> es el mismo en orden, para los tramos.</summary>
    Private ReadOnly _raiz As BvhNode
    Private ReadOnly _todas As Nodo() = {}

    Public Sub New(mallas As IEnumerable(Of LayerMesh))
        Dim l As New List(Of Cara)
        For Each m In mallas
            Dim opaca = m.Material.SiempreOpaco()
            For t = 0 To m.Tris.Length \ 3 - 1
                If Not m.EstaDibujado(t) Then Continue For
                Dim c As New Cara With {.Malla = m, .T = t, .I0 = m.Tris(t * 3), .I1 = m.Tris(t * 3 + 1), .I2 = m.Tris(t * 3 + 2), .Opaca = opaca}
                c.V0 = m.Pos(c.I0)
                c.V1 = m.Pos(c.I1)
                c.V2 = m.Pos(c.I2)
                Dim cara = Vector3.Cross(c.V1 - c.V0, c.V2 - c.V0)
                If cara = Vector3.Zero Then Continue For
                c.N = Vector3.Normalize(cara)
                l.Add(c)
            Next
        Next
        _caras = l.ToArray()
        If l.Count = 0 Then Return
        Dim cajas = Array.ConvertAll(_caras, Function(c) AABB.FromTriangle(c.V0, c.V1, c.V2)), centros = Array.ConvertAll(cajas, Function(b) b.Center)
        _raiz = BvhHelper.BuildBvh(cajas, centros, Enumerable.Range(0, l.Count).ToArray(), 0, l.Count, 0)
        _todas = EnOrden(_raiz)
    End Sub

    Private Shared Function EnOrden(raiz As BvhNode) As Nodo()
        Dim r As New List(Of Nodo)
        Pone(raiz, r)
        Return r.ToArray()
    End Function

    Private Shared Sub Pone(x As BvhNode, r As List(Of Nodo))
        Dim k = r.Count, n As New Nodo With {.Caja = x.Bounds, .Hojas = x.LeafIndices}
        r.Add(n)
        If Not x.IsLeaf Then
            Pone(x.Right, r)
            Pone(x.Left, r)
        End If
        n.Sigue = r.Count
        r(k) = n
    End Sub

    ''' <summary>El triangulo mas cercano, su punto, su normal y los pesos de sus tres vertices; -1 = no hay.</summary>
    Public Function MasCercanoCara(p As Vector3, ByRef q As Vector3, ByRef normal As Vector3, ByRef pesos As Vector3, Optional ByRef malla As LayerMesh = Nothing) As Integer
        If _raiz Is Nothing Then Return -1
        Dim mejor = Single.MaxValue, cual = -1
        BvhHelper.Nearest(_raiz, p,
            Function(i)
                Dim b0, b1, b2 As Single
                Return (ConformHelper.ClosestPointOnTriangle(p, _caras(i).V0, _caras(i).V1, _caras(i).V2, b0, b1, b2) - p).LengthSquared
            End Function, mejor, cual)
        If cual < 0 Then Return -1
        Dim c = _caras(cual)
        normal = c.N
        q = ConformHelper.ClosestPointOnTriangle(p, c.V0, c.V1, c.V2, pesos.X, pesos.Y, pesos.Z)
        malla = c.Malla
        Return c.T
    End Function

    ''' <summary>Todas las caras con tela que cruza el tramo, con su distancia: la malla y el triangulo de cada una.</summary>
    Public Sub Cruces(o As Vector3, d As Vector3, hasta As Single, r As List(Of Cruce))
        r.Clear()
        If hasta <= 0.0F Then Return
        Dim recta As New Recta(o, d), inv = New Vector3(1.0F / d.X, 1.0F / d.Y, 1.0F / d.Z), k = 0
        While k < _todas.Length
            If Not Toca(_todas(k).Caja, o, inv, hasta) Then
                k = _todas(k).Sigue
                Continue While
            End If
            If _todas(k).Hojas IsNot Nothing Then
                For Each i In _todas(k).Hojas
                    Dim w As Vector3, dist = CruzaCara(_caras(i), recta, hasta, w)
                    If dist >= 0.0F Then r.Add(New Cruce With {.Malla = _caras(i).Malla, .T = _caras(i).T, .Dist = dist, .W = w})
                Next
            End If
            k += 1
        End While
    End Sub

    ''' <summary>Por el tramo o + d·t, <paramref name="desde"/> &lt; t &lt; <paramref name="hasta"/>, pasa todavia mas luz que <paramref name="luz"/>, con lo que deja
    ''' pasar cada cara que se dibuja de ese lado.</summary>
    ''' <param name="tapo">Una cara opaca que tapo otro tramo parecido, para probarla primero (-1 = ninguna): no cambia la respuesta. Vuelve con la que tapo este.</param>
    ''' <param name="saltea">Las caras que no cuentan (entonces no se prueba ninguna primero); Nothing = cuentan todas.</param>
    Public Function DejaPasar(o As Vector3, d As Vector3, desde As Single, hasta As Single, luz As Single, atras As LayerMesh, ByRef tapo As Integer, Optional saltea As Func(Of LayerMesh, Integer, Boolean) = Nothing) As Boolean
        If hasta <= 0.0F Then Return True
        Dim queda = 1.0F, w As Vector3, recta As New Recta(o, d)
        If saltea Is Nothing AndAlso tapo >= 0 AndAlso CruzaCara(_caras(tapo), recta, hasta, w) > desde AndAlso SeDibujaDesde(_caras(tapo), d) Then Return False
        Dim inv = New Vector3(1.0F / d.X, 1.0F / d.Y, 1.0F / d.Z), k = 0
        While k < _todas.Length
            If Not Toca(_todas(k).Caja, o, inv, hasta) Then
                k = _todas(k).Sigue
                Continue While
            End If
            If _todas(k).Hojas IsNot Nothing Then
                For Each i In _todas(k).Hojas
                    If CruzaCara(_caras(i), recta, hasta, w) <= desde OrElse (saltea IsNot Nothing AndAlso saltea(_caras(i).Malla, _caras(i).T)) OrElse Not SeDibujaDesde(_caras(i), d) Then Continue For
                    If _caras(i).Opaca Then
                        tapo = i
                        Return False
                    End If
                    Dim m = _caras(i).Malla, i0 = _caras(i).I0, i1 = _caras(i).I1, i2 = _caras(i).I2, uv = m.Uv(i0) * w.X + m.Uv(i1) * w.Y + m.Uv(i2) * w.Z
                    queda *= 1.0F - m.Material.Opacidad(uv.X, uv.Y, m.AlfaDeVertice(i0) * w.X + m.AlfaDeVertice(i1) * w.Y + m.AlfaDeVertice(i2) * w.Z, If(m Is atras, Nothing, atras.Material), -d)
                    If queda <= luz Then Return False
                Next
            End If
            k += 1
        End While
        Return True
    End Function

    Private Shared Function SeDibujaDesde(ByRef c As Cara, d As Vector3) As Boolean
        Return If(Vector3.Dot(Vector3.Cross(c.V1 - c.V0, c.V2 - c.V0), d) > 0.0F, c.Malla.Material.Frente, c.Malla.Material.Dorso)
    End Function

    ''' <summary>El tramo o + d·t, 0 &lt;= t &lt;= <paramref name="hasta"/>, pasa por la caja. El factor cubre el redondeo de las tres operaciones (Ize 2013, Robust
    ''' BVH Ray Traversal).</summary>
    Private Shared Function Toca(ByRef b As AABB, ByRef o As Vector3, ByRef inv As Vector3, hasta As Single) As Boolean
        Dim desde = 0.0F
        Entre((b.Min.X - o.X) * inv.X, (b.Max.X - o.X) * inv.X, desde, hasta)
        If desde > hasta Then Return False
        Entre((b.Min.Y - o.Y) * inv.Y, (b.Max.Y - o.Y) * inv.Y, desde, hasta)
        If desde > hasta Then Return False
        Entre((b.Min.Z - o.Z) * inv.Z, (b.Max.Z - o.Z) * inv.Z, desde, hasta)
        Return desde <= hasta
    End Function

    ''' <summary>Achica el tramo a lo que cae entre dos lados de la caja. NaN = corre sobre uno de los dos: ese eje no descarta.</summary>
    Private Shared Sub Entre(x As Single, y As Single, ByRef desde As Single, ByRef hasta As Single)
        If x <= y Then
            desde = Math.Max(desde, x)
            hasta = Math.Min(hasta, y * 1.0000004F)
        ElseIf x > y Then
            desde = Math.Max(desde, y)
            hasta = Math.Min(hasta, x * 1.0000004F)
        End If
    End Sub

    ''' <summary>Donde cruza la recta la tela de una cara (por los agujeros de la textura se pasa), 0 &lt; t &lt; <paramref name="hasta"/>; -1 = no la cruza.</summary>
    Private Shared Function CruzaCara(ByRef c As Cara, ByRef recta As Recta, hasta As Single, ByRef w As Vector3) As Single
        Dim t As Single
        If Not recta.Cruza(c.V0, c.V1, c.V2, t, w) OrElse t <= 0.0F OrElse t >= hasta Then Return -1.0F
        If Not c.Opaca Then
            Dim m = c.Malla, uv = m.Uv(c.I0) * w.X + m.Uv(c.I1) * w.Y + m.Uv(c.I2) * w.Z
            If Not m.Material.Muestra(uv.X, uv.Y, m.AlfaDeVertice(c.I0) * w.X + m.AlfaDeVertice(c.I1) * w.Y + m.AlfaDeVertice(c.I2) * w.Z) Then Return -1.0F
        End If
        Return t
    End Function

    ''' <summary>La tela, ordenada para preguntar muchas veces si para un lado hay algo (no que, ni cuanto falta): cajas partidas por donde menos se tocan (la superficie de cada
    ''' mitad por sus caras). De que forma este ordenada no cambia la respuesta.</summary>
    Friend NotInheritable Class Rayos

        Private Structure Caja
            Public Menor, Mayor As Numerics.Vector3
            ''' <summary>Sus caras; Cuantas 0 = tiene ramas.</summary>
            Public Desde, Cuantas As Integer
            ''' <summary>La que sigue si esta no interesa.</summary>
            Public Sigue As Integer
        End Structure

        Private Const Tramos As Integer = 16

        Private ReadOnly _caras As Cara()
        ''' <summary>De cada una, cual es en la tela.</summary>
        Private ReadOnly _orden As Integer()
        Private ReadOnly _menor, _mayor As Numerics.Vector3()
        Private ReadOnly _cajas As New List(Of Caja)
        Private ReadOnly _todas As Caja()

        Public Sub New(tela As ClothSurface)
            _menor = Array.ConvertAll(tela._caras, Function(c) Num(Vector3.ComponentMin(c.V0, Vector3.ComponentMin(c.V1, c.V2))))
            _mayor = Array.ConvertAll(tela._caras, Function(c) Num(Vector3.ComponentMax(c.V0, Vector3.ComponentMax(c.V1, c.V2))))
            _orden = Enumerable.Range(0, _menor.Length).ToArray()
            If _orden.Length > 0 Then Divide(0, _orden.Length)
            _todas = _cajas.ToArray()
            _caras = Array.ConvertAll(_orden, Function(i) tela._caras(i))
        End Sub

        Private Shared Function Num(v As Vector3) As Numerics.Vector3
            Return New Numerics.Vector3(v.X, v.Y, v.Z)
        End Function

        Private Shared Function De(v As Numerics.Vector3, eje As Integer) As Single
            Return If(eje = 0, v.X, If(eje = 1, v.Y, v.Z))
        End Function

        Private Shared Function Superficie(menor As Numerics.Vector3, mayor As Numerics.Vector3) As Single
            Dim d = mayor - menor
            Return d.X * d.Y + d.Y * d.Z + d.Z * d.X
        End Function

        Private Sub Divide(desde As Integer, cuantas As Integer)
            Dim k = _cajas.Count, c As New Caja With {.Menor = New Numerics.Vector3(Single.MaxValue), .Mayor = New Numerics.Vector3(Single.MinValue)}, m0 = c.Menor, m1 = c.Mayor
            For i = desde To desde + cuantas - 1
                c.Menor = Numerics.Vector3.Min(c.Menor, _menor(_orden(i)))
                c.Mayor = Numerics.Vector3.Max(c.Mayor, _mayor(_orden(i)))
                Dim medio = _menor(_orden(i)) + _mayor(_orden(i))
                m0 = Numerics.Vector3.Min(m0, medio)
                m1 = Numerics.Vector3.Max(m1, medio)
            Next
            _cajas.Add(c)
            Dim mejor = Superficie(c.Menor, c.Mayor) * cuantas, ejeMejor = -1, corte = 0
            If cuantas > 2 Then
                For eje = 0 To 2
                    Dim ancho = De(m1, eje) - De(m0, eje)
                    If Not ancho > 0.0F Then Continue For
                    Dim n(Tramos - 1) As Integer, mn(Tramos - 1) As Numerics.Vector3, mx(Tramos - 1) As Numerics.Vector3
                    For b = 0 To Tramos - 1
                        mn(b) = New Numerics.Vector3(Single.MaxValue)
                        mx(b) = New Numerics.Vector3(Single.MinValue)
                    Next
                    For i = desde To desde + cuantas - 1
                        Dim b = Tramo(_orden(i), eje, De(m0, eje), ancho)
                        n(b) += 1
                        mn(b) = Numerics.Vector3.Min(mn(b), _menor(_orden(i)))
                        mx(b) = Numerics.Vector3.Max(mx(b), _mayor(_orden(i)))
                    Next
                    Dim der(Tramos - 1) As Single, a0 = New Numerics.Vector3(Single.MaxValue), a1 = New Numerics.Vector3(Single.MinValue), van = 0
                    For b = Tramos - 1 To 1 Step -1
                        a0 = Numerics.Vector3.Min(a0, mn(b))
                        a1 = Numerics.Vector3.Max(a1, mx(b))
                        van += n(b)
                        der(b) = If(van = 0, 0.0F, Superficie(a0, a1) * van)
                    Next
                    a0 = New Numerics.Vector3(Single.MaxValue)
                    a1 = New Numerics.Vector3(Single.MinValue)
                    van = 0
                    For b = 0 To Tramos - 2
                        a0 = Numerics.Vector3.Min(a0, mn(b))
                        a1 = Numerics.Vector3.Max(a1, mx(b))
                        van += n(b)
                        If van = 0 OrElse van = cuantas Then Continue For
                        Dim costo = Superficie(a0, a1) * van + der(b + 1)
                        If costo >= mejor Then Continue For
                        mejor = costo
                        ejeMejor = eje
                        corte = b
                    Next
                Next
            End If
            If ejeMejor < 0 Then
                c.Desde = desde
                c.Cuantas = cuantas
            Else
                Dim izq = desde, dere = desde + cuantas - 1, m = De(m0, ejeMejor), ancho = De(m1, ejeMejor) - m
                While izq <= dere
                    If Tramo(_orden(izq), ejeMejor, m, ancho) <= corte Then
                        izq += 1
                    Else
                        Dim x = _orden(izq)
                        _orden(izq) = _orden(dere)
                        _orden(dere) = x
                        dere -= 1
                    End If
                End While
                Divide(desde, izq - desde)
                Divide(izq, desde + cuantas - izq)
            End If
            c.Sigue = _cajas.Count
            _cajas(k) = c
        End Sub

        Private Function Tramo(cara As Integer, eje As Integer, desde As Single, ancho As Single) As Integer
            Return Math.Min(Tramos - 1, CInt(Math.Floor((De(_menor(cara), eje) + De(_mayor(cara), eje) - desde) / ancho * Tramos)))
        End Function

        ''' <summary>Desde o, para ese lado hay alguna tela.</summary>
        ''' <param name="cual">La que se encontro; se prueba primero.</param>
        Public Function HayTela(o As Vector3, d As Vector3, ByRef cual As Integer) As Boolean
            Dim recta As New Recta(o, d), w As Vector3
            If cual >= 0 AndAlso CruzaCara(_caras(cual), recta, Single.MaxValue, w) >= 0.0F Then Return True
            Dim desde = Num(o), inv = New Numerics.Vector3(Inversa(d.X), Inversa(d.Y), Inversa(d.Z)), k = 0
            While k < _todas.Length
                Dim a = (_todas(k).Menor - desde) * inv, b = (_todas(k).Mayor - desde) * inv, entra = Numerics.Vector3.Min(a, b), sale = Numerics.Vector3.Max(a, b)
                If Math.Max(Math.Max(entra.X, entra.Y), Math.Max(entra.Z, 0.0F)) > Math.Min(sale.X, Math.Min(sale.Y, sale.Z)) * 1.000001F Then
                    k = _todas(k).Sigue
                    Continue While
                End If
                For i = _todas(k).Desde To _todas(k).Desde + _todas(k).Cuantas - 1
                    If CruzaCara(_caras(i), recta, Single.MaxValue, w) < 0.0F Then Continue For
                    cual = i
                    Return True
                Next
                k += 1
            End While
            Return False
        End Function

        ''' <summary>Paralelo a una cara de la caja: tan lejos que no la cruza.</summary>
        Private Shared Function Inversa(x As Single) As Single
            Return If(Math.Abs(x) < 1.0E-20F, 1.0E+20F, 1.0F / x)
        End Function

    End Class

End Class
