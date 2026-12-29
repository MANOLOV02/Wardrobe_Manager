' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Threading.Tasks

''' <summary>Una capa vista como lo que encierra: cuanto envuelve su tela a un punto, y por donde se sale de ella.</summary>
Friend NotInheritable Class ClothSolid

    Private Structure Nodo
        Public Menor, Mayor, Centro, Suma As Vector3
        Public Radio As Single
        Public Desde, Cuantas, Otra As Integer
    End Structure

    Private ReadOnly _malla As LayerMesh()
    Private ReadOnly _t As Integer()
    Private ReadOnly _v0, _v1, _v2 As Vector3()
    ''' <summary>Que parte de la cara tiene tela (la textura la recorta).</summary>
    Private ReadOnly _tela As Single()
    ''' <summary>Las que por ahora no cuentan.</summary>
    Private ReadOnly _apagada As Boolean()
    Private ReadOnly _nodos As Nodo()

    ''' <param name="parte">Que parte de cada cara tiene tela; cero en las que no cuentan (el forro).</param>
    ''' <param name="apagada">Las que por ahora no cuentan, y puede que despues si (<see cref="Cuenta"/>).</param>
    Public Sub New(mallas As IEnumerable(Of LayerMesh), parte As Func(Of LayerMesh, Integer, Single), Optional apagada As Func(Of LayerMesh, Integer, Boolean) = Nothing)
        Dim l As New List(Of (M As LayerMesh, T As Integer, P As Single))
        For Each m In mallas
            For t = 0 To m.Tris.Length \ 3 - 1
                Dim p = If(m.EstaDibujado(t), parte(m, t), 0.0F)
                If p > 0.0F Then l.Add((m, t, p))
            Next
        Next
        Dim n = l.Count, orden = Enumerable.Range(0, n).ToArray(), medio = l.Select(Function(x) (x.M.Pos(x.M.Tris(x.T * 3)) + x.M.Pos(x.M.Tris(x.T * 3 + 1)) + x.M.Pos(x.M.Tris(x.T * 3 + 2))) / 3.0F).ToArray()
        _nodos = New Nodo(If(n > 0, Cuantos(n), 0) - 1) {}
        If n > 0 Then Divide(orden, medio, 0, n, 0)
        _malla = Array.ConvertAll(orden, Function(i) l(i).M)
        _t = Array.ConvertAll(orden, Function(i) l(i).T)
        _tela = Array.ConvertAll(orden, Function(i) l(i).P)
        _apagada = If(apagada Is Nothing, New Boolean(n - 1) {}, Array.ConvertAll(orden, Function(i) apagada(l(i).M, l(i).T)))
        _v0 = New Vector3(n - 1) {}
        _v1 = New Vector3(n - 1) {}
        _v2 = New Vector3(n - 1) {}
        For i = 0 To n - 1
            _v0(i) = _malla(i).Pos(_malla(i).Tris(_t(i) * 3))
            _v1(i) = _malla(i).Pos(_malla(i).Tris(_t(i) * 3 + 1))
            _v2(i) = _malla(i).Pos(_malla(i).Tris(_t(i) * 3 + 2))
        Next
        Parallel.For(0, _nodos.Length, Sub(k) _nodos(k) = Junta(_nodos(k)))
    End Sub

    ''' <summary>Cuantos nodos lleva un arbol de tantas caras.</summary>
    Private Shared Function Cuantos(caras As Integer) As Integer
        Return If(caras > 4, 1 + Cuantos(caras \ 2) + Cuantos(caras - caras \ 2), 1)
    End Function

    ' En orden: cada nodo, su primera rama entera y despues la otra (Otra = donde sigue si este no interesa). Cada rama ordena solo lo suyo: en varios hilos da lo mismo.
    Private Sub Divide(orden As Integer(), medio As Vector3(), desde As Integer, cuantas As Integer, k As Integer)
        _nodos(k) = New Nodo With {.Desde = desde, .Cuantas = cuantas, .Otra = k + Cuantos(cuantas)}
        If cuantas <= 4 Then Return
        Dim menor = New Vector3(Single.MaxValue), mayor = New Vector3(Single.MinValue)
        For i = desde To desde + cuantas - 1
            menor = Vector3.ComponentMin(menor, medio(orden(i)))
            mayor = Vector3.ComponentMax(mayor, medio(orden(i)))
        Next
        Dim d = mayor - menor, eje = If(d.X >= d.Y AndAlso d.X >= d.Z, 0, If(d.Y >= d.Z, 1, 2)), mitad = cuantas \ 2, otra = k + 1 + Cuantos(mitad)
        Array.Sort(orden, desde, cuantas, Comparer(Of Integer).Create(Function(a, b)
                                                                          Dim r = medio(a)(eje).CompareTo(medio(b)(eje))
                                                                          Return If(r <> 0, r, a.CompareTo(b))
                                                                      End Function))
        If cuantas > BvhHelper.ParallelFrom Then
            Parallel.Invoke(Sub() Divide(orden, medio, desde, mitad, k + 1), Sub() Divide(orden, medio, desde + mitad, cuantas - mitad, otra))
        Else
            Divide(orden, medio, desde, mitad, k + 1)
            Divide(orden, medio, desde + mitad, cuantas - mitad, otra)
        End If
    End Sub

    Private Function Junta(n As Nodo) As Nodo
        Dim area = 0.0F
        n.Menor = New Vector3(Single.MaxValue) : n.Mayor = New Vector3(Single.MinValue)
        For i = n.Desde To n.Desde + n.Cuantas - 1
            Dim c = Vector3.Cross(_v1(i) - _v0(i), _v2(i) - _v0(i)) * 0.5F, a = c.Length
            If Not _apagada(i) Then n.Suma += c * _tela(i)
            n.Centro += (_v0(i) + _v1(i) + _v2(i)) / 3.0F * a
            area += a
            n.Menor = Vector3.ComponentMin(n.Menor, Vector3.ComponentMin(_v0(i), Vector3.ComponentMin(_v1(i), _v2(i))))
            n.Mayor = Vector3.ComponentMax(n.Mayor, Vector3.ComponentMax(_v0(i), Vector3.ComponentMax(_v1(i), _v2(i))))
        Next
        n.Centro = If(area > 0.0F, n.Centro / area, (n.Menor + n.Mayor) / 2.0F)
        For i = n.Desde To n.Desde + n.Cuantas - 1
            n.Radio = Math.Max(n.Radio, Math.Max((_v0(i) - n.Centro).Length, Math.Max((_v1(i) - n.Centro).Length, (_v2(i) - n.Centro).Length)))
        Next
        Return n
    End Function

    ''' <summary>Cuanto lo envuelve: el promedio, para todos los lados, de las veces que se sale de la tela menos las que se entra (1 = adentro de una cerrada, 0 = afuera; en la
    ''' boca de una abierta, 1/2). Es la cuenta de los rayos hecha entera: el angulo solido de cada cara (Van Oosterom y Strackee 1983), y de lejos el de cada
    ''' grupo de caras (Barill y otros 2018).</summary>
    Public Function Envuelve(q As Vector3) As Single
        ' Afuera de la caja no se esta adentro, aunque varias hojas sumen mas de la mitad.
        If _nodos.Length = 0 OrElse Vector3.ComponentMin(q, _nodos(0).Menor) <> _nodos(0).Menor OrElse Vector3.ComponentMax(q, _nodos(0).Mayor) <> _nodos(0).Mayor Then Return 0.0F
        Dim r = 0.0, k = 0
        While k < _nodos.Length
            Dim n = _nodos(k), d = n.Centro - q, l = d.Length
            If l > 4.0F * n.Radio Then
                r += Vector3.Dot(n.Suma, d) / (CDbl(l) * l * l)
                k = n.Otra
                Continue While
            End If
            If n.Otra = k + 1 Then
                For i = n.Desde To n.Desde + n.Cuantas - 1
                    Dim a = _v0(i) - q, b = _v1(i) - q, c = _v2(i) - q, la = CDbl(a.Length), lb = CDbl(b.Length), lc = CDbl(c.Length)
                    r += 2.0 * _tela(i) * Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + CDbl(Vector3.Dot(a, b)) * lc + CDbl(Vector3.Dot(b, c)) * la + CDbl(Vector3.Dot(c, a)) * lb)
                Next
            End If
            k += 1
        End While
        Return CSng(r / (4.0 * Math.PI))
    End Function

    ''' <summary>De cada cara, su lugar aca; -1 = no tiene tela.</summary>
    Public Function Lugares() As Dictionary(Of LayerMesh, Integer())
        Dim r As New Dictionary(Of LayerMesh, Integer())
        For i = 0 To _malla.Length - 1
            Dim suyos As Integer() = Nothing
            If Not r.TryGetValue(_malla(i), suyos) Then
                suyos = Enumerable.Repeat(-1, _malla(i).Tris.Length \ 3).ToArray()
                r.Add(_malla(i), suyos)
            End If
            suyos(_t(i)) = i
        Next
        Return r
    End Function

    ''' <summary>La cara de ese lugar pasa a contar, o deja de hacerlo.</summary>
    Public Sub Cuenta(i As Integer, si As Boolean)
        If _apagada(i) <> si Then Return
        _apagada(i) = Not si
        Dim c = Vector3.Cross(_v1(i) - _v0(i), _v2(i) - _v0(i)) * (If(si, 0.5F, -0.5F) * _tela(i)), k = 0
        Do
            _nodos(k).Suma += c
            If _nodos(k).Otra = k + 1 Then Return
            k = If(i < _nodos(k + 1).Desde + _nodos(k + 1).Cuantas, k + 1, _nodos(k + 1).Otra)
        Loop
    End Sub

    ''' <summary>Para que lado queda el interior de la prenda, visto desde un punto de su tela: hacia donde, mirando el resto de la tela, mas se sale de ella. La que esta a menos de
    ''' <paramref name="lejos"/> es la misma tela, y no dice nada.</summary>
    Public Function Interior(q As Vector3, lejos As Single) As Vector3
        Dim r = Vector3.Zero, k = 0
        While k < _nodos.Length
            Dim n = _nodos(k), d = n.Centro - q, l = d.Length
            If l > 4.0F * n.Radio AndAlso l - n.Radio > lejos Then
                r += d * (Vector3.Dot(n.Suma, d) / (l * l * l * l))
                k = n.Otra
                Continue While
            End If
            If n.Otra = k + 1 Then
                For i = n.Desde To n.Desde + n.Cuantas - 1
                    Dim c = (_v0(i) + _v1(i) + _v2(i)) / 3.0F - q, lc = c.Length
                    If lc <= lejos OrElse _apagada(i) Then Continue For
                    r += c * (Vector3.Dot(Vector3.Cross(_v1(i) - _v0(i), _v2(i) - _v0(i)) * (0.5F * _tela(i)), c) / (lc * lc * lc * lc))
                Next
            End If
            k += 1
        End While
        Return r
    End Function

    ''' <summary>Por donde se sale mas cerca: el punto de la tela mas cercano que le da el dorso. False = no hay.</summary>
    Public Function Salida(q As Vector3, ByRef c As Vector3, ByRef w As Vector3, ByRef malla As LayerMesh, ByRef t As Integer) As Boolean
        Dim mejor = Single.MaxValue, k = 0, cual = -1
        While k < _nodos.Length
            Dim n = _nodos(k), e = Vector3.ComponentMax(Vector3.ComponentMax(n.Menor - q, q - n.Mayor), Vector3.Zero)
            If e.LengthSquared >= mejor Then
                k = n.Otra
                Continue While
            End If
            If n.Otra = k + 1 Then
                For i = n.Desde To n.Desde + n.Cuantas - 1
                    Dim b0, b1, b2 As Single, p = ConformHelper.ClosestPointOnTriangle(q, _v0(i), _v1(i), _v2(i), b0, b1, b2), l = (p - q).LengthSquared
                    If l >= mejor OrElse Vector3.Dot(Vector3.Cross(_v1(i) - _v0(i), _v2(i) - _v0(i)), _v0(i) - q) <= 0.0F Then Continue For
                    mejor = l : cual = i : c = p : w = New Vector3(b0, b1, b2)
                Next
            End If
            k += 1
        End While
        If cual < 0 Then Return False
        malla = _malla(cual)
        t = _t(cual)
        Return True
    End Function

End Class
