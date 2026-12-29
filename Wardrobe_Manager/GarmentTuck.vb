' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Collections.Concurrent
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>
''' Las prendas de una capa pasan por debajo de las que tienen encima.
'''
''' <para><b>Que esta cruzado</b>: el punto de la de encima, de los que se ven con su prenda sola, que quedo ADENTRO de la de abajo y la tiene al frente
''' (<see cref="Cruzado"/>). Se pregunta siempre de a dos capas.</para>
'''
''' <para><b>Como baja</b>: la tela de abajo por donde ese punto sale pasa a quedar detras de el. De todas las formas de cumplirlo, la que menos deforma la tela
''' (<see cref="Acomoda"/>): cada punto se corre casi lo mismo que sus vecinos y que la tela que tiene pegada, y lejos de ahi no se corre. Todo lo que se conecta se mueve
''' junto: no se abre ningun hueco. Se vuelve a mirar hasta que no queda ninguno.</para>
''' </summary>
Friend NotInheritable Class GarmentTuck

    ''' <summary>Un punto de tela de una prenda de encima.</summary>
    Friend NotInheritable Class Punto
        Public M As LayerMesh
        Public T As Integer
        Public P, N As Vector3
        ''' <summary>Se ve con su prenda sola (0 = todavia no se miro, 1 = si, 2 = no).</summary>
        Public Ve As Integer
    End Class

    ''' <summary>Las prendas de una capa: su tela, y de cada cara si es forro y que grosor tiene ahi la tela doble.</summary>
    Friend NotInheritable Class Encima
        Friend ReadOnly Mallas As List(Of LayerMesh)
        Friend ReadOnly Tela As ClothSurface
        Friend ReadOnly Medios As New List(Of Punto)
        Friend ReadOnly Aristas As New List(Of (M As LayerMesh, V0 As Integer, V1 As Integer, Ts As Integer()))
        Friend ReadOnly Forro As New Dictionary(Of LayerMesh, Boolean())
        ''' <summary>De cada cara, hasta donde llega a su espalda la ultima hoja de la misma tela.</summary>
        Friend ReadOnly Grosor As New Dictionary(Of LayerMesh, Single())
        ''' <summary>De cada cara, si es forro y su tela no le quedo a la espalda: ahi las dos hojas se cruzaron.</summary>
        Friend ReadOnly Cruzada As New Dictionary(Of LayerMesh, Boolean())

        Public Sub New(cuales As IEnumerable(Of LayerMesh), a As LayeringEngine.Ajustes, direcciones As Vector3(), ct As CancellationToken)
            Mallas = cuales.ToList()
            Tela = New ClothSurface(Mallas)
            For Each m In Mallas
                Forro(m) = New Boolean(m.Tris.Length \ 3 - 1) {}
                Grosor(m) = New Single(m.Tris.Length \ 3 - 1) {}
                Cruzada(m) = New Boolean(m.Tris.Length \ 3 - 1) {}
            Next
            If a.Grosor > 0.0F Then BuscaForros(a, direcciones, ct)
            For Each m In Mallas
                Dim suya = m
                For t = 0 To m.Tris.Length \ 3 - 1
                    Dim q = En(m, t, New Vector3(1.0F / 3.0F))
                    If q IsNot Nothing Then Medios.Add(q)
                Next
                Aristas.AddRange(AristasDe(m).Select(Function(x) (suya, x.V0, x.V1, x.Ts)))
            Next
        End Sub

        Private Shared Function Medio(m As LayerMesh, t As Integer) As Vector3
            Return (m.Pos(m.Tris(t * 3)) + m.Pos(m.Tris(t * 3 + 1)) + m.Pos(m.Tris(t * 3 + 2))) / 3.0F
        End Function

        ''' <summary>Una tela puede ser de varias hojas: caras que miran para lados opuestos a menos del grosor pedido, este cada una delante o detras de la otra. El forro son las que miran para el interior de la prenda, segun el resto
        ''' de su tela. Como eso depende de cuales son forro, se parte de una estimacion (la que tiene mas lados libres de tela es la de afuera) y se corrige hasta que nada cambia.</summary>
        Private Sub BuscaForros(a As LayeringEngine.Ajustes, direcciones As Vector3(), ct As CancellationToken)
            Dim hojas As New Dictionary(Of (LayerMesh, Integer), List(Of (Cual As (LayerMesh, Integer), Lejos As Single, Atras As Boolean))), apenas = a.Separacion / 100.0F
            For Each m In Mallas
                Dim suya = m, suyas(m.Tris.Length \ 3 - 1) As List(Of (Cual As (LayerMesh, Integer), Lejos As Single, Atras As Boolean))
                Parallel.For(0, suyas.Length,
                    Sub(t)
                        Dim q = En(suya, t, New Vector3(1.0F / 3.0F)), cruces As New List(Of ClothSurface.Cruce)
                        If q Is Nothing Then Return
                        ' Para los dos lados: en una tela rota o doblada las dos hojas se cruzan, y la otra puede quedar adelante.
                        Tela.Cruces(q.P + q.N * a.Grosor, -q.N, 2.0F * a.Grosor, cruces)
                        suyas(t) = cruces.Where(Function(z) Vector3.Dot(z.Malla.CaraDe(z.T, z.Malla.Pos), q.N) < 0.0F).Select(Function(z) ((z.Malla, z.T), Math.Max(0.0F, z.Dist - a.Grosor), z.Dist >= a.Grosor - apenas)).ToList()
                    End Sub)
                For t = 0 To suyas.Length - 1
                    If suyas(t) IsNot Nothing AndAlso suyas(t).Count > 0 Then hojas((m, t)) = suyas(t)
                Next
            Next
            If hojas.Count = 0 Then Return
            Dim rayos As New ClothSurface.Rayos(Tela), quienes = hojas.Keys.Concat(hojas.Values.SelectMany(Function(x) x.Select(Function(y) y.Cual))).Distinct().ToArray(), cuantos(quienes.Length - 1) As Integer
            ' Lo que tapo a la cara anterior desde ese lado casi siempre tapa a la que sigue: se prueba primero.
            Parallel.ForEach(Partitioner.Create(0, quienes.Length), New ParallelOptions With {.CancellationToken = ct}, Function() Enumerable.Repeat(-1, direcciones.Length).ToArray(),
                Function(tramo, estado, tapo)
                    For i = tramo.Item1 To tramo.Item2 - 1
                        Dim n = Unidad(quienes(i).Item1.CaraDe(quienes(i).Item2, quienes(i).Item1.Pos)), p = Medio(quienes(i).Item1, quienes(i).Item2) + n * apenas
                        For k = 0 To direcciones.Length - 1
                            If Vector3.Dot(n, direcciones(k)) > 0.0F AndAlso rayos.HayTela(p, direcciones(k), tapo(k)) Then cuantos(i) += 1
                        Next
                    Next
                    Return tapo
                End Function,
                Sub(tapo)
                End Sub)
            Dim tapados = Enumerable.Range(0, quienes.Length).ToDictionary(Function(i) quienes(i), Function(i) cuantos(i))
            For Each h In hojas
                Forro(h.Key.Item1)(h.Key.Item2) = h.Value.Any(Function(x) tapados(x.Cual) < tapados(h.Key))
                Grosor(h.Key.Item1)(h.Key.Item2) = h.Value.Max(Function(x) x.Lejos)
            Next
            ' De a una, cada cara segun como estan las otras en ese momento: cada cambio baja la misma cuenta (la de una red simetrica, Hopfield 1982), y por eso termina. Todas a la
            ' vez, dos vecinas se pueden pasar el lugar para siempre.
            Dim cuales = hojas.Keys.ToArray(), parte = Mallas.ToDictionary(Function(m) m, Function(m) ConTelaDe(m, ct))
            Dim cuerpo_ As New ClothSolid(Mallas, Function(m, t) parte(m)(t), Function(m, t) Forro(m)(t)), lugar = cuerpo_.Lugares()
            Dim cambia = Function(h As (Cual As LayerMesh, T As Integer)) Forro(h.Cual)(h.T) <> (Vector3.Dot(cuerpo_.Interior(Medio(h.Cual, h.T), a.Grosor), h.Cual.CaraDe(h.T, h.Cual.Pos)) > 0.0F)
            Dim hubo As Integer, estuvo As New List(Of Boolean())
            Do
                hubo = 0
                Dim mira(cuales.Length - 1) As Boolean
                Parallel.For(0, cuales.Length, New ParallelOptions With {.CancellationToken = ct}, Sub(i) mira(i) = cambia(cuales(i)))
                For i = 0 To cuales.Length - 1
                    If Not mira(i) OrElse Not cambia(cuales(i)) Then Continue For
                    Dim h = cuales(i), esForro = Not Forro(h.Item1)(h.Item2)
                    Forro(h.Item1)(h.Item2) = esForro
                    If lugar(h.Item1)(h.Item2) >= 0 Then cuerpo_.Cuenta(lugar(h.Item1)(h.Item2), Not esForro)
                    hubo += 1
                Next
                ' La cuenta agrupa las caras lejanas: puede no bajar por un redondeo. Un estado que ya estuvo no va a otro lado.
                Dim esta = Array.ConvertAll(cuales, Function(h) Forro(h.Item1)(h.Item2))
                If estuvo.Exists(Function(x) x.AsSpan().SequenceEqual(esta)) Then Exit Do
                estuvo.Add(esta)
            Loop While hubo > 0
            For Each h In hojas
                Cruzada(h.Key.Item1)(h.Key.Item2) = Forro(h.Key.Item1)(h.Key.Item2) AndAlso Not h.Value.Any(Function(x) x.Atras)
            Next
        End Sub

        ''' <summary>El punto de esa cara con esos pesos; Nothing = ahi no hay tela.</summary>
        Friend Shared Function En(m As LayerMesh, t As Integer, w As Vector3) As Punto
            If Not m.EstaDibujado(t) Then Return Nothing
            Dim i0 = m.Tris(t * 3), i1 = m.Tris(t * 3 + 1), i2 = m.Tris(t * 3 + 2), n = Unidad(m.CaraDe(t, m.Pos)), uv = m.Uv(i0) * w.X + m.Uv(i1) * w.Y + m.Uv(i2) * w.Z
            If n = Vector3.Zero OrElse Not m.Material.Muestra(uv.X, uv.Y, m.AlfaDeVertice(i0) * w.X + m.AlfaDeVertice(i1) * w.Y + m.AlfaDeVertice(i2) * w.Z) Then Return Nothing
            Return New Punto With {.M = m, .T = t, .N = n, .P = m.Pos(i0) * w.X + m.Pos(i1) * w.Y + m.Pos(i2) * w.Z}
        End Function
    End Class

    ''' <summary>Lo que quedo de una prenda de la capa.</summary>
    Friend NotInheritable Class Resultado
        Public Pos As Vector3()
        ''' <summary>Por vertice, cuanto acompana a la tela que lo tapa (1 = del todo).</summary>
        Public Acompana As Single()
        ''' <summary>Los triangulos que siguen cruzados con alguna prenda de encima.</summary>
        Public Asoman As New HashSet(Of Integer)
        Public SeCorto As Boolean
        ''' <summary>La cuenta de como se corre la tela se corto antes de cerrar.</summary>
        Public NoCerro As Boolean
    End Class

    Private NotInheritable Class Prenda
        Public M As LayerMesh
        Public Desde As Integer
        Public Propios As Integer()
        Public Aristas As (V0 As Integer, V1 As Integer, Ts As Integer())()
        Public TsDeVertice As Integer()()
        ''' <summary>Que parte de cada cara tiene tela; cero en el forro.</summary>
        Public Parte As Single()
    End Class

    Private NotInheritable Class EnSuLugar
        Public Tela As ClothSurface
        Public Cuerpo As ClothSolid
        Public ReadOnly De As New Dictionary(Of LayerMesh, Prenda)
    End Class

    ''' <summary>Un punto de la tela (tres vertices con sus pesos) tiene que correrse al menos G hacia H desde donde vino.</summary>
    Private Structure Cota
        Public I0, I1, I2 As Integer
        Public W, H As Vector3
        Public G As Single
    End Structure

    ''' <summary>Un vertice y otro punto de tela que lo acompana, con la fuerza del vinculo.</summary>
    Private Structure Vinculo
        Public V, I0, I1, I2 As Integer
        Public W As Vector3
        Public Fuerza As Double
    End Structure

    Private Structure Pedido
        Public Q As Punto
        Public De As Prenda
        Public T As Integer
        Public C As Cota
        Public Falta As Single
    End Structure

    ''' <summary>Con cuanta fuerza, de la propia tela (<see cref="_comun"/>), se ajustan los pedidos en cada pasada: cambia cuantas pasadas hacen falta y, si la cuenta cierra, no a donde se
    ''' llega.</summary>
    Private Const FirmezaInicial As Double = 0.1
    Private _firmeza As Double = FirmezaInicial
    ''' <summary>Cada cuantas pasadas se revisa <see cref="_firmeza"/>, y cuanto tiene que errar para cambiarla: los de OSQP (Stellato y otros 2020).</summary>
    Private Const CadaCuanto As Integer = 25, Desparejo As Double = 5.0

    Private ReadOnly _a As LayeringEngine.Ajustes
    ''' <summary>La precision de la cuenta: un corrimiento de menos de una centesima de la separacion no cambia quien tapa a quien.</summary>
    Private ReadOnly _resto As Single
    Private ReadOnly _opciones As ParallelOptions
    Private ReadOnly _capa As New List(Of Prenda)
    Private ReadOnly _encima As List(Of Encima)
    ''' <summary>La capa que baja, como vino.</summary>
    Private ReadOnly _propia As Encima
    Private ReadOnly _direcciones As Vector3()
    ''' <summary>El coseno del angulo pedido.</summary>
    Private ReadOnly _alFrente As Single
    Private ReadOnly _base As Vector3()
    ''' <summary>De cada vertice, el que se mueve por el: el de su costura, tambien cuando la costura une dos formas de la capa.</summary>
    Private ReadOnly _uno As Integer()
    ''' <summary>La superficie de tela que le toca a cada vertice.</summary>
    Private ReadOnly _area As Single()
    ''' <summary>Cuanto tira cada vertice de cada otro (la matriz de la energia, por filas) y de si mismo.</summary>
    Private ReadOnly _con As Integer()()
    Private ReadOnly _tira As Double()()
    Private ReadOnly _propio As Double()
    ''' <summary>Cuanto resistiria cada vertice si todas sus caras fueran equilateras: lo que tira de el la tela comun. Un vinculo muy duro (el forro pegado, una cara casi sin area) solo lleva
    ''' al otro con el, no lo ata al resto: con su propia dureza de medida, la cuenta no termina de cerrar.</summary>
    Private ReadOnly _comun As Double()
    Private _pos, _corre As Vector3()
    Private _acompana As Single()
    Private _seCorto, _noCerro As Boolean
    ''' <summary>De cada punto contra cada cara de la que baja, su ultimo pedido.</summary>
    Private ReadOnly _cotas As New Dictionary(Of (LayerMesh, Integer, Vector3i, LayerMesh, Integer), Cota)
    ''' <summary>Con cuanto empuja cada pedido, de la cuenta anterior: la que sigue arranca de ahi.</summary>
    Private ReadOnly _fuerza As New Dictionary(Of (LayerMesh, Integer, Vector3i, LayerMesh, Integer), Double)
    Private ReadOnly _puntos As New Dictionary(Of (LayerMesh, Integer, Vector3i), Punto)

    Public Shared Function Direcciones(a As LayeringEngine.Ajustes) As Vector3()
        Return OutsideVisibility.MedioJuego(a.Direcciones \ 2).SelectMany(Function(x) {x, -x}).ToArray()
    End Function

    ''' <param name="encima">Las capas de encima, ya donde van a quedar.</param>
    ''' <param name="propia">Devuelve la que baja como vino, ya analizada.</param>
    Public Shared Function Mete(capa As IList(Of LayerMesh), encima As List(Of Encima), a As LayeringEngine.Ajustes, ct As CancellationToken, ByRef propia As Encima) As List(Of Resultado)
        Dim o As New GarmentTuck(capa, encima, a, ct), quedan = o.Baja()
        propia = o._propia
        Return o._capa.Select(
            Function(x)
                Dim r As New Resultado With {.Pos = o.Lugares(x), .SeCorto = o._seCorto, .NoCerro = o._noCerro, .Acompana = Enumerable.Range(0, x.M.Pos.Length).Select(Function(v) o._acompana(o._uno(x.Desde + x.M.Soldado(v)))).ToArray()}
                r.Asoman.UnionWith(quedan.Where(Function(p) p.De Is x).Select(Function(p) p.T))
                Return r
            End Function).ToList()
    End Function

    Private Sub New(capa As IList(Of LayerMesh), encima As List(Of Encima), a As LayeringEngine.Ajustes, ct As CancellationToken)
        _a = a
        _resto = a.Separacion / 100.0F
        _opciones = New ParallelOptions With {.CancellationToken = ct}
        _encima = encima
        _direcciones = Direcciones(a)
        _alFrente = If(a.Angulo >= 90.0F, 0.0F, MathF.Cos(a.Angulo * MathF.PI / 180.0F))
        _propia = New Encima(capa, a, _direcciones, ct)
        Dim propia = _propia, n = 0
        For Each m In capa
            Dim k = m, parte = ConTelaDe(m, ct), nv = m.Pos.Length, de = Enumerable.Range(0, m.Tris.Length).Where(Function(i) k.EstaDibujado(i \ 3)).ToLookup(Function(i) k.Soldado(k.Tris(i)), Function(i) i \ 3)
            _capa.Add(New Prenda With {.M = m, .Desde = n, .Propios = Enumerable.Range(0, nv).Where(Function(v) de.Contains(v)).ToArray(), .Aristas = AristasDe(m),
                .TsDeVertice = Enumerable.Range(0, nv).Select(Function(v) de(v).ToArray()).ToArray(),
                .Parte = Enumerable.Range(0, m.Tris.Length \ 3).Select(Function(t) If(propia.Forro(k)(t), 0.0F, parte(t))).ToArray()})
            n += nv
        Next
        _base = capa.SelectMany(Function(m) m.Pos).ToArray()
        _uno = Juntos()
        _pos = CType(_base.Clone(), Vector3())
        _corre = New Vector3(n - 1) {}
        _acompana = New Single(n - 1) {}
        _area = New Single(n - 1) {}
        For Each x In _capa
            For t = 0 To x.M.Tris.Length \ 3 - 1
                If Not x.M.EstaDibujado(t) Then Continue For
                Dim tercio = x.M.CaraDe(t, x.M.Pos).Length / 6.0F
                For i = 0 To 2
                    _area(_uno(x.Desde + x.M.Soldado(x.M.Tris(t * 3 + i)))) += tercio
                Next
            Next
        Next
        Dim aristas = _capa.SelectMany(Function(x) x.Aristas.Select(
            Function(e) New Vinculo With {.V = _uno(x.Desde + e.V0), .I0 = _uno(x.Desde + e.V1), .I1 = _uno(x.Desde + e.V1), .I2 = _uno(x.Desde + e.V1), .W = Vector3.UnitX,
                .Fuerza = e.Ts.Sum(Function(t) Cotangente(x.M, t, e.V0, e.V1)) / 2.0}))
        Dim filas = Enumerable.Range(0, n).Select(Function(v) New Dictionary(Of Integer, Double)).ToArray()
        _propio = Array.ConvertAll(_area, Function(x) x / (CDbl(a.Extension) * a.Extension))
        _comun = CType(_propio.Clone(), Double())
        For Each x In _capa
            For Each e In x.Aristas
                ' La cotangente de 60 grados, media por cara.
                _comun(_uno(x.Desde + e.V0)) += e.Ts.Length / (2.0 * Math.Sqrt(3.0))
                _comun(_uno(x.Desde + e.V1)) += e.Ts.Length / (2.0 * Math.Sqrt(3.0))
            Next
        Next
        For Each e In aristas.Concat(Pegados(propia.Tela))
            Dim quien = {e.V, e.I0, e.I1, e.I2}, cuanto = {1.0F, -e.W.X, -e.W.Y, -e.W.Z}
            For i = 0 To 3
                For j = 0 To 3
                    Dim f = e.Fuerza * cuanto(i) * cuanto(j)
                    If f = 0.0 Then Continue For
                    If quien(i) = quien(j) Then
                        _propio(quien(i)) += f
                    Else
                        filas(quien(i))(quien(j)) = filas(quien(i)).GetValueOrDefault(quien(j)) + f
                    End If
                Next
            Next
        Next
        _con = Array.ConvertAll(filas, Function(x) x.Keys.ToArray())
        _tira = Array.ConvertAll(filas, Function(x) x.Values.ToArray())
    End Sub


    ''' <summary>De cada cara dibujada, que parte tiene tela.</summary>
    Private Shared Function ConTelaDe(m As LayerMesh, ct As CancellationToken) As Single()
        Return m.ParteConTela(ct).Select(Function(x, t) If(m.EstaDibujado(t), x, 0.0F)).ToArray()
    End Function

    Private Function Lugares(x As Prenda) As Vector3()
        Return _pos.AsSpan(x.Desde, x.M.Pos.Length).ToArray()
    End Function

    Private Function DondeEsta() As EnSuLugar
        Dim r As New EnSuLugar
        For Each x In _capa
            r.De(x.M.Con(Lugares(x), x.M.Dibujado, x.M.Pesos)) = x
        Next
        r.Tela = New ClothSurface(r.De.Keys)
        r.Cuerpo = New ClothSolid(r.De.Keys, Function(m, t) r.De(m).Parte(t))
        Return r
    End Function

    ''' <summary>Corre la capa hasta que nada quede cruzado, y devuelve lo que al final lo sigue estando.</summary>
    Private Function Baja() As List(Of Pedido)
        Dim menos = Single.MaxValue, quedan As New List(Of Pedido), mejor = _pos, suAcompana = _acompana, suNoCerro = False
        For vuelta = 0 To _a.Vueltas
            Dim ahora = DondeEsta(), cruzados As New ConcurrentBag(Of Pedido)
            For Each s In _encima
                Mira(s, ahora, cruzados)
            Next
            Dim lista = cruzados.OrderBy(Function(z) z.Q.T).ThenBy(Function(z) z.Q.P.X).ThenBy(Function(z) z.Q.P.Y).ThenBy(Function(z) z.Q.P.Z).ToList(), cuanto = lista.Sum(Function(x) x.Falta)
            If cuanto < menos Then
                menos = cuanto
                quedan = lista
                mejor = _pos
                suAcompana = _acompana
                suNoCerro = _noCerro
            End If
            If lista.Count = 0 Then Exit For
            If vuelta = _a.Vueltas Then
                _seCorto = True
                Exit For
            End If
            For Each x In lista
                _cotas(Clave(x)) = x.C
            Next
            Acomoda()
            Dim otra(_pos.Length - 1) As Vector3
            For Each x In _capa
                For v = 0 To x.M.Pos.Length - 1
                    otra(x.Desde + v) = _base(x.Desde + v) + _corre(_uno(x.Desde + x.M.Soldado(v)))
                Next
            Next
            _pos = otra
        Next
        _pos = mejor
        _acompana = suAcompana
        _noCerro = suNoCerro
        Return quedan
    End Function

    Private Function Clave(x As Pedido) As (LayerMesh, Integer, Vector3i, LayerMesh, Integer)
        Dim k = Clave(x.Q)
        Return (k.Item1, k.Item2, k.Item3, x.De.M, x.T)
    End Function

    ''' <summary>Dos puntos de una misma cara a menos de la separacion son el mismo.</summary>
    Private Function Clave(q As Punto) As (LayerMesh, Integer, Vector3i)
        Return (q.M, q.T, New Vector3i(CInt(q.P.X / _a.Separacion), CInt(q.P.Y / _a.Separacion), CInt(q.P.Z / _a.Separacion)))
    End Function

    ''' <summary>Los puntos de una capa de encima donde se mira: el medio de cada una de sus caras, y donde las dos telas se acercan o se cruzan, para que nada pase por el
    ''' medio de una cara grande.</summary>
    Private Sub Mira(s As Encima, ahora As EnSuLugar, cruzados As ConcurrentBag(Of Pedido))
        Dim hay As New ConcurrentBag(Of Punto)
        Dim cerca = Sub(p As Vector3)
                        Dim q, n, w As Vector3, m As LayerMesh = Nothing, t = s.Tela.MasCercanoCara(p, q, n, w, m)
                        If t >= 0 Then hay.Add(Encima.En(m, t, w))
                    End Sub
        For Each prenda In _capa
            Dim x = prenda
            Parallel.ForEach(x.Propios, _opciones, Sub(v) cerca(_pos(x.Desde + v)))
            Parallel.ForEach(x.Aristas, _opciones,
                Sub(y)
                    Dim o = _pos(x.Desde + y.V0), e = _pos(x.Desde + y.V1) - o
                    For Each k In Tramos(s.Tela, o, e)
                        cerca(o + e * k)
                    Next
                End Sub)
        Next
        Parallel.ForEach(s.Aristas, _opciones,
            Sub(y)
                Dim o = y.M.Pos(y.V0), e = y.M.Pos(y.V1) - o
                For Each k In Tramos(ahora.Tela, o, e)
                    For Each t In y.Ts
                        Dim w As Vector3
                        For i = 0 To 2
                            Dim v = y.M.Soldado(y.M.Tris(t * 3 + i))
                            w(i) = If(v = y.V0, 1.0F - k, If(v = y.V1, k, 0.0F))
                        Next
                        hay.Add(Encima.En(y.M, t, w))
                    Next
                Next
            End Sub)
        Dim suyos = hay.Where(Function(q) q IsNot Nothing).GroupBy(Function(q) Clave(q)).Select(
            Function(g)
                Dim q As Punto = Nothing
                If Not _puntos.TryGetValue(g.Key, q) Then
                    q = g.OrderBy(Function(z) z.P.X).ThenBy(Function(z) z.P.Y).ThenBy(Function(z) z.P.Z).First()
                    _puntos.Add(g.Key, q)
                End If
                Return q
            End Function).ToList()
        Parallel.ForEach(s.Medios.Concat(suyos), _opciones,
            Sub(q)
                Dim x As Pedido = Nothing
                If Cruzado(q, s, ahora, x) Then cruzados.Add(x)
            End Sub)
    End Sub

    ''' <summary>De una arista que cruza una tela, el medio de cada tramo entre dos cruces (0 a 1); ninguno si no la cruza.</summary>
    Private Shared Function Tramos(tela As ClothSurface, o As Vector3, e As Vector3) As List(Of Single)
        Dim cruces As New List(Of ClothSurface.Cruce), l = e.Length, r As New List(Of Single)
        If l = 0.0F Then Return r
        tela.Cruces(o, e / l, l, cruces)
        If cruces.Count = 0 Then Return r
        Dim antes = 0.0F
        For Each d In cruces.Select(Function(z) z.Dist).OrderBy(Function(z) z).Append(l)
            r.Add((antes + d) / 2.0F / l)
            antes = d
        Next
        Return r
    End Function

    ''' <summary>Ese punto esta cruzado con la capa:
    ''' <br/>1) quedo adentro de ella: lo envuelve mas de la mitad de los lados (la mitad es lo que da un punto parado en la boca de la prenda);
    ''' <br/>2) la tiene al frente: la tela por donde sale mira para el mismo lado que la suya, hasta el angulo pedido (si no, lo atraviesa: un tobillo en la tapa de una bota; o
    ''' es la cara de adentro de una prenda apoyada);
    ''' <br/>3) se ve con su prenda sola.
    ''' <br/>Deja en x lo que esa tela se tiene que correr, a lo largo de su propia normal: lo justo para que, frente al punto, quede detras de la de encima (de sus dos caras si es
    ''' doble). Es el corrimiento mas corto que la baja eso; empujarla contra la de encima ademas la haria resbalar sobre si misma, que la estira sin bajarla.</summary>
    Private Function Cruzado(q As Punto, s As Encima, ahora As EnSuLugar, ByRef x As Pedido) As Boolean
        If q.Ve = 2 OrElse s.Forro(q.M)(q.T) OrElse ahora.Cuerpo.Envuelve(q.P) <= 0.5F Then Return False
        Dim c, w As Vector3, malla As LayerMesh = Nothing, t As Integer
        If Not ahora.Cuerpo.Salida(q.P, c, w, malla, t) Then Return False
        Dim suya = Unidad(malla.CaraDe(t, malla.Pos)), mira = Vector3.Dot(suya, q.N)
        If mira <= _alFrente Then Return False
        If q.Ve = 0 Then q.Ve = If(SeVe(q, s.Tela), 1, 2)
        If q.Ve = 2 Then Return False
        Dim alto = Vector3.Dot(c - q.P, q.N), y = ahora.De(malla), m = y.M, hasta = _a.Separacion + s.Grosor(q.M)(q.T)
        x.Q = q
        x.De = y
        x.T = t
        x.Falta = Math.Max(0.0F, alto) + hasta
        x.C.W = w
        x.C.I0 = _uno(y.Desde + m.Soldado(m.Tris(t * 3)))
        x.C.I1 = _uno(y.Desde + m.Soldado(m.Tris(t * 3 + 1)))
        x.C.I2 = _uno(y.Desde + m.Soldado(m.Tris(t * 3 + 2)))
        x.C.H = -suya
        x.C.G = (alto + hasta) * mira + Vector3.Dot(En(_corre, x.C), x.C.H)
        Return True
    End Function

    Private Function SeVe(q As Punto, tela As ClothSurface) As Boolean
        Dim tapo = -1
        For Each d In _direcciones
            If Vector3.Dot(q.N, d) > 0.0F AndAlso tela.DejaPasar(q.P, d, _a.Sesgo, Single.MaxValue, _a.Luz, q.M, tapo) Then Return True
        Next
        Return False
    End Function

    ' ─── Como se corre la tela ───────────────────────────────────────────────

    Private Shared Function En(l As Vector3(), ByRef c As Cota) As Vector3
        Return l(c.I0) * c.W.X + l(c.I1) * c.W.Y + l(c.I2) * c.W.Z
    End Function

    Private Shared Function En(l As Vector3d(), ByRef c As Cota) As Vector3d
        Return l(c.I0) * c.W.X + l(c.I1) * c.W.Y + l(c.I2) * c.W.Z
    End Function

    Private Shared Function De(p As Vector3) As Vector3d
        Return New Vector3d(p.X, p.Y, p.Z)
    End Function

    ''' <summary>El corrimiento que cumple todo lo pedido deformando lo menos posible: la suma de lo que cada punto se aparta de sus vecinos (la energia de una membrana), de la tela
    ''' que tiene pegada, y de donde vino, medido en el largo pedido: mas largo, se angosta mas de a poco. Es un problema convexo con una sola solucion: direcciones
    ''' alternadas de los multiplicadores (Boyd y otros 2011; Stellato y otros 2020), y adentro gradientes conjugados.</summary>
    Private Sub Acomoda()
        _noCerro = True
        Dim cgBien = True, claves = _cotas.Keys.ToArray(), cotas = _cotas.Values.ToArray(), n = _corre.Length, diag = _propio, deQuien = DeCadaVertice(cotas)
        Dim rigido = Array.ConvertAll(cotas, Function(c) (_firmeza * (_comun(c.I0) * c.W.X + _comun(c.I1) * c.W.Y + _comun(c.I2) * c.W.Z))), fuerza = Array.ConvertAll(claves, Function(k) _fuerza.GetValueOrDefault(k)), x = Array.ConvertAll(_corre, Function(p) New Vector3d(p.X, p.Y, p.Z)), precio = CType(diag.Clone(), Double())
        Dim z = Array.ConvertAll(cotas, Function(c) Math.Max(c.G, Vector3d.Dot(En(x, c), De(c.H))))
        Dim cobra = Sub()
                        diag.CopyTo(precio, 0)
                        For i = 0 To cotas.Length - 1
                            Dim c = cotas(i)
                            precio(c.I0) += rigido(i) * c.W.X * c.W.X / 3.0
                            precio(c.I1) += rigido(i) * c.W.Y * c.W.Y / 3.0
                            precio(c.I2) += rigido(i) * c.W.Z * c.W.Z / 3.0
                        Next
                    End Sub
        cobra()
        For it = 1 To _a.Pasadas
            _opciones.CancellationToken.ThrowIfCancellationRequested()
            Dim b(n - 1) As Vector3d
            For i = 0 To cotas.Length - 1
                Dim c = cotas(i), h = De(c.H) * (fuerza(i) + rigido(i) * z(i))
                b(c.I0) += h * c.W.X
                b(c.I1) += h * c.W.Y
                b(c.I2) += h * c.W.Z
            Next
            cgBien = Resuelve(x, b, precio, Sub(p, r) Aplica(p, r, cotas, rigido, deQuien))
            Dim peor = 0.0, cambio = 0.0, antes = CType(z.Clone(), Double())
            For i = 0 To cotas.Length - 1
                Dim baja = Vector3d.Dot(En(x, cotas(i)), De(cotas(i).H)), mezcla = 1.6 * baja - 0.6 * z(i), nuevo = Math.Max(cotas(i).G, mezcla - fuerza(i) / rigido(i))
                ' Es fuerza + rigido * (nuevo - mezcla), sin restar dos numeros casi iguales: el pedido que se suelta queda en cero justo, no apoyado por un resto.
                fuerza(i) = Math.Max(0.0, fuerza(i) + rigido(i) * (cotas(i).G - mezcla))
                cambio = Math.Max(cambio, Math.Abs(nuevo - z(i)))
                z(i) = nuevo
                peor = Math.Max(peor, cotas(i).G - baja)
            Next
            ' Lo que falta de la forma es una fuerza: la firmeza por lo que cambio.
            If peor <= _resto * 10.0F AndAlso cambio * Math.Max(1.0, _firmeza / FirmezaInicial) <= _resto * 10.0F Then
                _noCerro = Not cgBien
                Exit For
            End If
            If it Mod CadaCuanto = 0 Then
                Dim falta = Reparte(x, cotas, z, antes, fuerza, rigido)
                If falta > Desparejo OrElse falta < 1.0 / Desparejo Then
                    _firmeza *= falta
                    rigido = Array.ConvertAll(rigido, Function(y) y * falta)
                    cobra()
                End If
            End If
        Next
        For v = 0 To n - 1
            If x(v).LengthSquared < _resto * _resto Then x(v) = Vector3d.Zero
        Next
        _corre = Array.ConvertAll(x, Function(p) MeshGeometry.ToV3(p))
        For i = 0 To cotas.Length - 1
            _fuerza(claves(i)) = fuerza(i)
        Next
        Acompanan(cotas, fuerza, diag)
    End Sub

    ''' <summary>Por cuanto hay que multiplicar la firmeza para que los pedidos y la forma de la tela se cumplan a la par (Stellato y otros 2020, 5.2): la raiz de lo que falta de unos sobre lo
    ''' que falta de la otra, cada uno contra su propio tamano. Lo que falta de la forma, sin la sobrerrelajacion: alcanza para elegir la firmeza.</summary>
    Private Shared Function Reparte(x As Vector3d(), cotas As Cota(), z As Double(), antes As Double(), fuerza As Double(), rigido As Double()) As Double
        Dim falta = 0.0, tamano = 0.0, tira(x.Length - 1) As Vector3d, sostiene(x.Length - 1) As Vector3d
        For i = 0 To cotas.Length - 1
            Dim c = cotas(i), h = De(c.H), baja = Vector3d.Dot(En(x, c), h), mueve = h * (rigido(i) * (z(i) - antes(i))), f = h * fuerza(i)
            falta = Math.Max(falta, Math.Abs(baja - z(i)))
            tamano = Math.Max(tamano, Math.Max(Math.Abs(baja), Math.Abs(z(i))))
            tira(c.I0) += mueve * c.W.X : tira(c.I1) += mueve * c.W.Y : tira(c.I2) += mueve * c.W.Z
            sostiene(c.I0) += f * c.W.X : sostiene(c.I1) += f * c.W.Y : sostiene(c.I2) += f * c.W.Z
        Next
        Dim suya = Math.Sqrt(tira.Max(Function(p) p.LengthSquared)), entera = Math.Sqrt(sostiene.Max(Function(p) p.LengthSquared))
        If falta = 0.0 OrElse tamano = 0.0 OrElse suya = 0.0 OrElse entera = 0.0 Then Return 1.0
        Return Math.Sqrt((falta / tamano) / (suya / entera))
    End Function

    ''' <summary>Cuanto acompana cada vertice a la tela que lo tapa: del todo donde quedo apoyado contra ella, y de ahi en mas cada vez menos, repartido igual que el corrimiento.</summary>
    Private Sub Acompanan(cotas As Cota(), fuerza As Double(), diag As Double())
        Dim n = _corre.Length, fijo(n - 1) As Boolean, x(n - 1) As Vector3d, b(n - 1) As Vector3d, uno(n - 1) As Vector3d, r(n - 1) As Vector3d
        For i = 0 To cotas.Length - 1
            If fuerza(i) <= 0.0 Then Continue For
            If cotas(i).W.X > 0.0F Then fijo(cotas(i).I0) = True
            If cotas(i).W.Y > 0.0F Then fijo(cotas(i).I1) = True
            If cotas(i).W.Z > 0.0F Then fijo(cotas(i).I2) = True
        Next
        For v = 0 To n - 1
            If fijo(v) Then uno(v) = Vector3d.UnitX
        Next
        Aplica(uno, r, Nothing, Nothing, Nothing)
        For v = 0 To n - 1
            If Not fijo(v) Then b(v) = -r(v)
        Next
        Resuelve(x, b, diag,
            Sub(p, q)
                Aplica(p, q, Nothing, Nothing, Nothing)
                For v = 0 To n - 1
                    If fijo(v) Then q(v) = p(v) * diag(v)
                Next
            End Sub)
        _acompana = Enumerable.Range(0, n).Select(Function(v) If(fijo(v), 1.0F, If(_corre(v) = Vector3.Zero, 0.0F, CSng(Math.Clamp(x(v).X, 0.0, 1.0))))).ToArray()
    End Sub

    ''' <summary>De cada vertice, los pedidos en los que entra y con que peso.</summary>
    Private Function DeCadaVertice(cotas As Cota()) As (I As Integer, W As Single)()()
        Dim r(_corre.Length - 1) As List(Of (I As Integer, W As Single))
        For i = 0 To cotas.Length - 1
            Dim c = cotas(i), quien = {c.I0, c.I1, c.I2}
            For k = 0 To 2
                If c.W(k) = 0.0F Then Continue For
                If r(quien(k)) Is Nothing Then r(quien(k)) = New List(Of (I As Integer, W As Single))
                r(quien(k)).Add((i, c.W(k)))
            Next
        Next
        Return Array.ConvertAll(r, Function(x) x?.ToArray())
    End Function

    ''' <summary>La fuerza con que responde la tela a ese corrimiento, mas la de los pedidos.</summary>
    Private Sub Aplica(p As Vector3d(), r As Vector3d(), cotas As Cota(), rigido As Double(), deQuien As (I As Integer, W As Single)()())
        Dim tiro As Vector3d() = Nothing
        If cotas IsNot Nothing Then
            tiro = New Vector3d(cotas.Length - 1) {}
            Parallel.For(0, cotas.Length, Sub(i) tiro(i) = De(cotas(i).H) * (rigido(i) * Vector3d.Dot(En(p, cotas(i)), De(cotas(i).H))))
        End If
        Parallel.ForEach(Partitioner.Create(0, p.Length),
            Sub(tramo)
                For v = tramo.Item1 To tramo.Item2 - 1
                    Dim s = p(v) * _propio(v), con = _con(v), tira = _tira(v)
                    For k = 0 To con.Length - 1
                        s += p(con(k)) * tira(k)
                    Next
                    If tiro IsNot Nothing AndAlso deQuien(v) IsNot Nothing Then
                        For Each x In deQuien(v)
                            s += tiro(x.I) * x.W
                        Next
                    End If
                    r(v) = s
                Next
            End Sub)
    End Sub

    ''' <summary>Gradientes conjugados, con la diagonal de precondicionador. False = no llego.</summary>
    Private Function Resuelve(x As Vector3d(), b As Vector3d(), diag As Double(), aplica As Action(Of Vector3d(), Vector3d())) As Boolean
        Dim n = x.Length, r(n - 1) As Vector3d, p(n - 1) As Vector3d, ap(n - 1) As Vector3d, rz = 0.0, meta = 0.0
        aplica(x, r)
        For v = 0 To n - 1
            r(v) = b(v) - r(v)
            If diag(v) <= 0.0 Then Continue For
            p(v) = r(v) / diag(v)
            rz += Vector3d.Dot(r(v), p(v))
            meta += b(v).LengthSquared / diag(v)
        Next
        meta *= 1.0E-8
        For it = 1 To n
            If rz <= meta Then
                Return True
            End If
            _opciones.CancellationToken.ThrowIfCancellationRequested()
            aplica(p, ap)
            Dim pap = 0.0
            For v = 0 To n - 1
                pap += Vector3d.Dot(p(v), ap(v))
            Next
            ' La energia es convexa: no puede pasar salvo que el redondeo se la coma.
            If Not pap > 0.0 Then Return False
            Dim k = rz / pap, otro = 0.0
            For v = 0 To n - 1
                x(v) += p(v) * k
                r(v) -= ap(v) * k
                If diag(v) > 0.0 Then otro += r(v).LengthSquared / diag(v)
            Next
            Dim beta = otro / rz
            rz = otro
            For v = 0 To n - 1
                p(v) = If(diag(v) > 0.0, r(v) / diag(v), Vector3d.Zero) + p(v) * beta
            Next
        Next
        Return False
    End Function

    ''' <summary>De cada vertice, la primera tela de su capa que tiene adelante y la primera que tiene atras: se acompanan tanto mas cuanto mas cerca estan. La otra cara de la misma
    ''' tela (espalda con espalda a menos del grosor pedido o, donde las dos hojas se cruzan, su forro adelante), siempre; otra pieza no cosida, si se pide; lo cosido ya se mueve junto. Dos que se miran por afuera con aire en el medio (la
    ''' manga y el costado, los dos muslos) no se acompanan.</summary>
    Private Function Pegados(todas As ClothSurface) As IEnumerable(Of Vinculo)
        Dim hechos As New ConcurrentBag(Of Vinculo), desdeDe = _capa.ToDictionary(Function(z) z.M, Function(z) z.Desde)
        For Each prenda In _capa
            Dim x = prenda, m = x.M, pieza = Piezas(m.Pos.Length, x.Aristas)
            ' Las caras que salen de ese punto, tambien las de otra forma cosida ahi: estan a cero de distancia y no son la tela de adelante ni la de atras.
            Dim sale = Function(z As ClothSurface.Cruce, v As Integer)
                           For i = 0 To 2
                               If _uno(desdeDe(z.Malla) + z.Malla.Soldado(z.Malla.Tris(z.T * 3 + i))) = _uno(x.Desde + v) Then Return True
                           Next
                           Return False
                       End Function
            Parallel.ForEach(x.Propios, _opciones,
                Sub(v)
                    Dim n = Vector3.Zero, cruces As New List(Of ClothSurface.Cruce)
                    For Each t In x.TsDeVertice(v)
                        n += m.CaraDe(t, m.Pos)
                    Next
                    If n = Vector3.Zero Then Return
                    n = Vector3.Normalize(n)
                    For lado = -1 To 1 Step 2
                        Dim c As ClothSurface.Cruce = Nothing
                        ' Desde apenas al otro lado: la otra cara de la misma tela puede estar en el mismo lugar.
                        todas.Cruces(m.Pos(v) - n * (lado * _resto), n * lado, Single.MaxValue, cruces)
                        For Each z In cruces
                            If (c.Malla IsNot Nothing AndAlso z.Dist >= c.Dist) OrElse sale(z, v) Then Continue For
                            c = z
                        Next
                        If c.Malla Is Nothing Then Continue For
                        Dim enfrentadas = Vector3.Dot(c.Malla.CaraDe(c.T, c.Malla.Pos), n) < 0.0F, mismaTela = enfrentadas AndAlso c.Dist <= _a.Grosor + _resto AndAlso (lado < 0 OrElse _propia.Cruzada(c.Malla)(c.T) <> x.TsDeVertice(v).Any(Function(t) _propia.Cruzada(m)(t))), cosida = c.Malla Is m AndAlso pieza(m.Soldado(m.Tris(c.T * 3))) = pieza(v)
                        If Not mismaTela AndAlso (Not _a.Pegadas OrElse cosida OrElse (lado > 0 AndAlso enfrentadas)) Then Continue For
                        Dim o = desdeDe(c.Malla), suya = c.Malla
                        hechos.Add(New Vinculo With {.V = _uno(x.Desde + v), .W = c.W, .Fuerza = CDbl(_area(_uno(x.Desde + v))) / Math.Max((c.Dist - _resto) * (c.Dist - _resto), _resto * _resto), .I0 = _uno(o + suya.Soldado(suya.Tris(c.T * 3))), .I1 = _uno(o + suya.Soldado(suya.Tris(c.T * 3 + 1))), .I2 = _uno(o + suya.Soldado(suya.Tris(c.T * 3 + 2)))})
                    Next
                End Sub)
        Next
        Return hechos.OrderBy(Function(z) z.V).ThenBy(Function(z) z.I0).ThenBy(Function(z) z.I1).ThenBy(Function(z) z.I2).ThenBy(Function(z) z.Fuerza)
    End Function

    ''' <summary>La cotangente del angulo de esa cara que mira a la arista: con la mitad de la suma de las dos, la energia es la de una membrana, este como este partida en triangulos
    ''' (Pinkall y Polthier 1993). En doble y con la misma area para los tres angulos: en una cara casi sin area son muy grandes y se cancelan entre si.</summary>
    Private Shared Function Cotangente(m As LayerMesh, t As Integer, v0 As Integer, v1 As Integer) As Double
        Dim p = Function(v As Integer) De(m.Pos(v)), esquina = Function(i As Integer) m.Soldado(m.Tris(t * 3 + i))
        Dim doble = Vector3d.Cross(p(esquina(1)) - p(esquina(0)), p(esquina(2)) - p(esquina(0))).Length
        If doble = 0.0 Then Return 0.0
        For i = 0 To 2
            Dim k = esquina(i)
            If k <> v0 AndAlso k <> v1 Then Return Vector3d.Dot(p(v0) - p(k), p(v1) - p(k)) / doble
        Next
        Return 0.0
    End Function

    ''' <summary>Los puntos de dos formas de la capa que estan en el mismo lugar (el torso y las mangas) son uno: si no, cada forma baja por su lado y la costura se abre. En el mismo lugar es a menos de una
    ''' centesima de la separacion de fabrica (la precision de la cuenta), se haya elegido la que sea: cada forma llega al mundo por sus propios huesos, y el redondeo separa los puntos de una costura mas que la tolerancia con que se sueldan los de una sola malla.</summary>
    Private Function Juntos() As Integer()
        Dim r = Enumerable.Range(0, _base.Length).ToArray()
        If _capa.Count < 2 Then Return r
        Dim cerca = LayeringEngine.Ajustes.PorDefecto().Separacion / 100.0F
        Dim celda = Function(p As Vector3) New Vector3i(CInt(MathF.Floor(p.X / cerca)), CInt(MathF.Floor(p.Y / cerca)), CInt(MathF.Floor(p.Z / cerca))), hay As New Dictionary(Of Vector3i, List(Of Integer))
        For Each x In _capa
            For Each v In x.Propios
                Dim yo = x.Desde + v, mia = celda(_base(yo)), cual = -1
                For i = -1 To 1
                    For j = -1 To 1
                        For k = -1 To 1
                            Dim suyos As List(Of Integer) = Nothing
                            If Not hay.TryGetValue(mia + New Vector3i(i, j, k), suyos) Then Continue For
                            For Each otro In suyos
                                If otro < x.Desde AndAlso (_base(otro) - _base(yo)).LengthSquared <= cerca * cerca AndAlso (cual < 0 OrElse otro < cual) Then cual = otro
                            Next
                        Next
                    Next
                Next
                If cual >= 0 Then r(yo) = r(cual)
                Dim lista As List(Of Integer) = Nothing
                If Not hay.TryGetValue(mia, lista) Then
                    lista = New List(Of Integer)
                    hay.Add(mia, lista)
                End If
                lista.Add(yo)
            Next
        Next
        Return r
    End Function

    ''' <summary>De cada punto soldado, a que pieza de tela cosida pertenece (las que se tocan por una arista).</summary>
    Private Shared Function Piezas(n As Integer, aristas As (V0 As Integer, V1 As Integer, Ts As Integer())()) As Integer()
        Dim r = Enumerable.Range(0, n).ToArray()
        Dim raiz = Function(v As Integer)
                       While r(v) <> v
                           r(v) = r(r(v))
                           v = r(v)
                       End While
                       Return v
                   End Function
        For Each e In aristas
            r(raiz(e.V0)) = raiz(e.V1)
        Next
        Return Enumerable.Range(0, n).Select(Function(v) raiz(v)).ToArray()
    End Function

    ' ─── Cuentas ─────────────────────────────────────────────────────────────

    Private Shared Function Arista(a As Integer, b As Integer) As (Menor As Integer, Mayor As Integer)
        Return (Math.Min(a, b), Math.Max(a, b))
    End Function

    Private Shared Function Unidad(x As Vector3) As Vector3
        Dim l = x.Length
        Return If(l > 0.0F, x / l, Vector3.Zero)
    End Function

    ''' <summary>Las aristas que se dibujan, por punto soldado, con sus triangulos.</summary>
    Private Shared Function AristasDe(m As LayerMesh) As (V0 As Integer, V1 As Integer, Ts As Integer())()
        Return Enumerable.Range(0, m.Tris.Length).Where(Function(i) m.EstaDibujado(i \ 3)).
            GroupBy(Function(i) Arista(m.Soldado(m.Tris(i)), m.Soldado(m.Tris(If(i Mod 3 = 2, i - 2, i + 1)))), Function(i) i \ 3).
            Where(Function(g) g.Key.Menor <> g.Key.Mayor).Select(Function(g) (g.Key.Menor, g.Key.Mayor, g.ToArray())).ToArray()
    End Function

End Class
