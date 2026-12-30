' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>
''' Que triangulos no se ven desde ningun lado. En vez de tirar rayos desde cada punto, se mira la escena entera desde afuera en direcciones
''' repartidas por toda la esfera (mapas de profundidad ortograficos): cada mapa contesta por todos los triangulos a la vez. Cada eje se mira por sus dos
''' puntas en la misma pasada.
'''
''' <para>Por vista: 1) la profundidad de lo que tapa del todo; 2) cada triangulo todavia sin ver se prueba pixel por pixel hasta el primero que pase
''' (lo que ya se vio no se vuelve a mirar). La profundidad es la del plano del triangulo en el centro del pixel, en las dos pasadas: dos telas separadas
''' una fraccion de pixel no se confunden.</para>
'''
''' <para><b>Transparencia por punto</b>, con la ley del motor (<see cref="LayerMaterial.Opacidad"/>): lo agujereado no escribe en sus agujeros, y lo
''' que deja pasar parte de la luz va a una lista por pixel que se compone en orden. Una cara que el juego no dibuja de ese lado no tapa ni se ve. Los
''' agujeros del propio triangulo que se mira NO lo ocultan: ante la duda, se ve.</para>
''' </summary>
Friend NotInheritable Class OutsideVisibility

    Friend NotInheritable Class Forma
        Public Malla As LayerMesh
        Public Pos As Vector3()
        ''' <summary>Se pregunta que se ve de ella.</summary>
        Public Cambia As Boolean
        Public Tapa As Boolean
        ''' <summary>El resultado: por triangulo, en cuantas vistas se vio y en cuantas podia verse (esto ultimo, solo si no alcanza con una).</summary>
        Public Vistas As Integer()
        Public Posibles As Integer()
        Friend Normal As Vector3()
        Friend Opaca As Boolean
        ''' <summary>Tapa o no tapa, sin medias tintas y sin importar contra quien: alcanza con el mapa de profundidad.</summary>
        Friend TodoONada As Boolean

        Friend Function Esta(t As Integer) As Boolean
            Return Malla.EstaDibujado(t)
        End Function

        Friend Function SePregunta(t As Integer) As Boolean
            Return Cambia AndAlso Esta(t)
        End Function
    End Class

    ''' <summary>Un fragmento que deja pasar parte de la luz.</summary>
    Private Structure Velo
        Public Pixel As Integer
        Public Z, U, V, Alfa As Single
        Public Forma As Integer
    End Structure

    ''' <summary>Lo de un hilo: los dos mapas (visto desde +d y desde -d) y sus velos.</summary>
    Private NotInheritable Class Lienzo
        Public ReadOnly Z(1)() As Single
        Public ReadOnly Velos(1) As List(Of Velo)
        ''' <summary>Por pixel, el primero de los suyos en Velos (ya ordenados) + 1.</summary>
        Public ReadOnly Primero(1)() As Integer

        Public Sub New(n As Integer)
            For s = 0 To 1
                Z(s) = New Single(n - 1) {}
                Velos(s) = New List(Of Velo)
                Primero(s) = New Integer(n - 1) {}
            Next
        End Sub
    End Class

    Private ReadOnly _formas As IList(Of Forma)
    Private ReadOnly _sesgo, _luz, _pixel As Single
    Private ReadOnly _senoRasante As Double
    ''' <summary>Con certeza pedida, a un triangulo le alcanza una vista para no volver a mirarlo.</summary>
    Private ReadOnly _alcanzaUna As Boolean
    ''' <summary>Cuantos triangulos de los que se pregunta no se vieron todavia: con una vista alcanza, en cero se termina.</summary>
    Private _sinVer As Integer

    ''' <param name="pixel">El tamano del pixel: la abertura mas chica que se busca.</param>
    ''' <param name="sesgo">Lo que tapa tiene que estar al menos asi de adelante.</param>
    ''' <param name="rasante">Grados: de mas de costado que esto un triangulo no se considera visto.</param>
    ''' <param name="luz">La luz que todavia pasa con la que ya cuenta como tapado.</param>
    Public Shared Sub Mira(formas As IList(Of Forma), direcciones As Integer, pixel As Single, sesgo As Single, rasante As Single, luz As Single, alcanzaUna As Boolean,
                           avisa As Action(Of Integer), ct As CancellationToken)
        Dim o As New OutsideVisibility(formas, pixel, sesgo, rasante, luz, alcanzaUna)
        o.Corre(direcciones \ 2, avisa, ct)
    End Sub

    Private Sub New(formas As IList(Of Forma), pixel As Single, sesgo As Single, rasante As Single, luz As Single, alcanzaUna As Boolean)
        _formas = formas
        _pixel = pixel
        _sesgo = sesgo
        _luz = luz
        _senoRasante = Math.Sin(rasante * Math.PI / 180.0)
        _alcanzaUna = alcanzaUna
        For Each f In formas
            Dim nt = f.Malla.Tris.Length \ 3, tris = f.Malla.Tris
            f.Vistas = New Integer(nt - 1) {}
            f.Posibles = New Integer(nt - 1) {}
            f.Normal = New Vector3(nt - 1) {}
            For t = 0 To nt - 1
                f.Normal(t) = MeshGeometry.NormalDeCara(f.Pos(tris(t * 3)), f.Pos(tris(t * 3 + 1)), f.Pos(tris(t * 3 + 2)))
            Next
            f.Opaca = f.Malla.Material.SiempreOpaco()
            f.TodoONada = f.Opaca OrElse f.Malla.Material.TodoONada()
        Next
    End Sub

    ''' <summary>Medio juego de direcciones, uniforme por area sobre la semiesfera (la otra mitad son sus opuestas), con espiral aurea: siempre las mismas.</summary>
    Friend Shared Function MedioJuego(n As Integer) As Vector3()
        Dim r(n - 1) As Vector3, aureo = Math.PI * (3.0 - Math.Sqrt(5.0))
        For i = 0 To n - 1
            Dim z = (i + 0.5) / n, s = Math.Sqrt(1.0 - z * z), a = aureo * i
            r(i) = New Vector3(CSng(s * Math.Cos(a)), CSng(s * Math.Sin(a)), CSng(z))
        Next
        Return r
    End Function

    Private Sub Corre(ejes As Integer, avisa As Action(Of Integer), ct As CancellationToken)
        ' Solo se mira donde esta lo que se pregunta.
        Dim mn = New Vector3(Single.MaxValue), mx = New Vector3(Single.MinValue)
        For Each f In _formas
            For t = 0 To f.Vistas.Length - 1
                If Not f.SePregunta(t) Then Continue For
                _sinVer += 1
                For k = 0 To 2
                    mn = Vector3.ComponentMin(mn, f.Pos(f.Malla.Tris(t * 3 + k)))
                    mx = Vector3.ComponentMax(mx, f.Pos(f.Malla.Tris(t * 3 + k)))
                Next
            Next
        Next
        If mn.X > mx.X Then Return
        ' Cada hilo lleva dos mapas y sus indices, 16 bytes por pixel, y lo que tapa a medias: por cada lado, 24 bytes por cada pixel de esa tela (vista de frente es cuando mas
        ' ocupa), en una lista que crece al doble. Tantos hilos como entren en la memoria que hay.
        Dim direcciones = MedioJuego(ejes), hechos = 0, mayor = direcciones.Max(Function(d) Vista.Pixeles(d, mn, mx, _pixel)), aMedias = 0.0
        For Each f In _formas
            If Not f.Tapa OrElse f.TodoONada Then Continue For
            For t = 0 To f.Vistas.Length - 1
                If f.Esta(t) Then aMedias += f.Malla.CaraDe(t, f.Pos).Length / 2.0 / (CDbl(_pixel) * _pixel)
            Next
        Next
        Dim porHilo = 16.0 * mayor + 2.0 * 2.0 * 24.0 * aMedias, libre = Math.Min(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes - GC.GetTotalMemory(False), CDbl(New Microsoft.VisualBasic.Devices.ComputerInfo().AvailablePhysicalMemory))
        If mayor > Array.MaxLength OrElse 16.0 * mayor > libre Then Throw New InvalidOperationException("There is not enough memory to look for an opening that small on these shapes: raise Smallest opening.")
        Dim hilos = CInt(Math.Max(1.0, Math.Min(Environment.ProcessorCount, Math.Floor(libre / porHilo))))
        Parallel.ForEach(direcciones, New ParallelOptions With {.CancellationToken = ct, .MaxDegreeOfParallelism = hilos},
            Function() New Lienzo(0),
            Function(d, estado, l)
                If _alcanzaUna AndAlso Volatile.Read(_sinVer) = 0 Then
                    estado.Stop()
                    Return l
                End If
                Dim v As New Vista(d, mn, mx, _pixel)
                Dim lienzo = If(l.Z(0).Length < v.W * v.H, New Lienzo(Math.Max(v.W * v.H, CInt(Math.Ceiling(mayor)))), l)
                Una(v, lienzo)
                avisa?.Invoke(CInt(Interlocked.Increment(hechos) * 100L \ ejes))
                Return lienzo
            End Function,
            Sub(l)
            End Sub)
    End Sub

    ''' <summary>La proyeccion de una vista: x, y en pixeles; z = que tan cerca esta del ojo que mira desde +d.</summary>
    Private Structure Vista
        Public ReadOnly D, U, V As Vector3
        Public ReadOnly U0, V0, Escala As Single
        Public ReadOnly W, H As Integer

        Public Sub New(direccion As Vector3, mn As Vector3, mx As Vector3, pixel As Single)
            D = direccion
            U = Vector3.Normalize(Vector3.Cross(If(Math.Abs(D.Z) < 0.9F, Vector3.UnitZ, Vector3.UnitX), D))
            V = Vector3.Cross(D, U)
            Dim c = (mn + mx) / 2.0F, s = (mx - mn) / 2.0F
            Dim ru = Math.Abs(U.X) * s.X + Math.Abs(U.Y) * s.Y + Math.Abs(U.Z) * s.Z, rv = Math.Abs(V.X) * s.X + Math.Abs(V.Y) * s.Y + Math.Abs(V.Z) * s.Z
            Escala = 1.0F / pixel
            ' La cuadricula no depende de cuanto se mira: multiplos enteros del pixel.
            U0 = MathF.Floor((Vector3.Dot(c, U) - ru) * Escala - 1.0F) * pixel
            V0 = MathF.Floor((Vector3.Dot(c, V) - rv) * Escala - 1.0F) * pixel
            W = CInt(Math.Ceiling((Vector3.Dot(c, U) + ru - U0) * Escala)) + 2
            H = CInt(Math.Ceiling((Vector3.Dot(c, V) + rv - V0) * Escala)) + 2
        End Sub

        ''' <summary>Cuantos pixeles lleva, sin armarla: con un pixel muy chico no entran en un entero.</summary>
        Public Shared Function Pixeles(d As Vector3, mn As Vector3, mx As Vector3, pixel As Single) As Double
            Dim u = Vector3.Normalize(Vector3.Cross(If(Math.Abs(d.Z) < 0.9F, Vector3.UnitZ, Vector3.UnitX), d)), v = Vector3.Cross(d, u), s = mx - mn
            Return ((Math.Abs(u.X) * CDbl(s.X) + Math.Abs(u.Y) * s.Y + Math.Abs(u.Z) * s.Z) / pixel + 5.0) * ((Math.Abs(v.X) * CDbl(s.X) + Math.Abs(v.Y) * s.Y + Math.Abs(v.Z) * s.Z) / pixel + 5.0)
        End Function

        Public Function De(p As Vector3) As Vector3
            Return New Vector3((Vector3.Dot(p, U) - U0) * Escala, (Vector3.Dot(p, V) - V0) * Escala, Vector3.Dot(p, D))
        End Function
    End Structure

    ''' <summary>Un triangulo proyectado: sus renglones y el plano de su profundidad.</summary>
    Private Structure Plano
        Public A, B, C As Vector3
        Public Y0, Y1 As Integer
        ''' <summary>z = Z0 + Zx * x + Zy * y.</summary>
        Public Z0, Zx, Zy As Double

        ''' <summary>False = de canto: no tiene area en esta vista.</summary>
        Public Function Arma(pa As Vector3, pb As Vector3, pc As Vector3) As Boolean
            A = pa
            B = pb
            C = pc
            Dim abx = CDbl(B.X) - A.X, aby = CDbl(B.Y) - A.Y, acx = CDbl(C.X) - A.X, acy = CDbl(C.Y) - A.Y
            Dim det = abx * acy - aby * acx
            If det = 0.0 Then Return False
            Dim abz = CDbl(B.Z) - A.Z, acz = CDbl(C.Z) - A.Z
            Zx = (abz * acy - acz * aby) / det
            Zy = (acz * abx - abz * acx) / det
            Z0 = A.Z - Zx * A.X - Zy * A.Y
            Y0 = CInt(Math.Ceiling(CDbl(Math.Min(A.Y, Math.Min(B.Y, C.Y))) - 0.5))
            Y1 = CInt(Math.Floor(CDbl(Math.Max(A.Y, Math.Max(B.Y, C.Y))) - 0.5))
            Return True
        End Function

        ''' <summary>Los pixeles de un renglon cuyo centro cae adentro o en el borde. La arista se corta igual para los dos triangulos que la
        ''' comparten (de la punta de abajo a la de arriba): entre los dos no queda ningun pixel sin dueno.</summary>
        Public Sub Renglon(y As Integer, ByRef x0 As Integer, ByRef x1 As Integer)
            Dim mn = Double.MaxValue, mx = Double.MinValue, yc = y + 0.5
            Corta(A, B, yc, mn, mx)
            Corta(B, C, yc, mn, mx)
            Corta(C, A, yc, mn, mx)
            x0 = CInt(Math.Ceiling(mn - 0.5))
            x1 = CInt(Math.Floor(mx - 0.5))
        End Sub

        Private Shared Sub Corta(p As Vector3, q As Vector3, yc As Double, ByRef mn As Double, ByRef mx As Double)
            If p.Y > q.Y OrElse (p.Y = q.Y AndAlso p.X > q.X) Then
                Dim t = p
                p = q
                q = t
            End If
            If yc < p.Y OrElse yc > q.Y Then Return
            If p.Y = q.Y Then
                mn = Math.Min(mn, p.X)
                mx = Math.Max(mx, q.X)
                Return
            End If
            Dim x = p.X + (yc - p.Y) * (CDbl(q.X) - p.X) / (CDbl(q.Y) - p.Y)
            mn = Math.Min(mn, x)
            mx = Math.Max(mx, x)
        End Sub

        Public Sub Baricentricas(x As Double, y As Double, ByRef wb As Single, ByRef wc As Single)
            Dim abx = CDbl(B.X) - A.X, aby = CDbl(B.Y) - A.Y, acx = CDbl(C.X) - A.X, acy = CDbl(C.Y) - A.Y, det = abx * acy - aby * acx
            wb = CSng(((x - A.X) * acy - (y - A.Y) * acx) / det)
            wc = CSng((abx * (y - A.Y) - aby * (x - A.X)) / det)
        End Sub
    End Structure

    Private Sub Una(v As Vista, l As Lienzo)
        For s = 0 To 1
            Array.Fill(l.Z(s), Single.MinValue, 0, v.W * v.H)
            For Each x In l.Velos(s)
                l.Primero(s)(x.Pixel) = 0
            Next
            l.Velos(s).Clear()
        Next
        Dim puntos(_formas.Count - 1)() As Vector3
        For k = 0 To _formas.Count - 1
            Dim p = _formas(k).Pos, q(p.Length - 1) As Vector3
            For i = 0 To p.Length - 1
                q(i) = v.De(p(i))
            Next
            puntos(k) = q
        Next

        ' 1) Lo que tapa.
        For k = 0 To _formas.Count - 1
            If _formas(k).Tapa Then Tapa(k, puntos(k), v, l)
        Next
        For s = 0 To 1
            Dim velos = l.Velos(s)
            velos.Sort(Function(a, b) If(a.Pixel <> b.Pixel, a.Pixel.CompareTo(b.Pixel), b.Z.CompareTo(a.Z)))
            For i = velos.Count - 1 To 0 Step -1
                l.Primero(s)(velos(i).Pixel) = i + 1
            Next
        Next

        ' 2) Lo que se pregunta.
        For k = 0 To _formas.Count - 1
            If _formas(k).Cambia Then Pregunta(k, puntos(k), v, l)
        Next
    End Sub

    Private Sub Tapa(k As Integer, q As Vector3(), v As Vista, l As Lienzo)
        Dim f = _formas(k), mat = f.Malla.Material, tris = f.Malla.Tris, pl As Plano = Nothing, z0 = l.Z(0), z1 = l.Z(1)
        For t = 0 To f.Vistas.Length - 1
            If Not f.Esta(t) Then Continue For
            Dim c = Vector3.Dot(f.Normal(t), v.D)
            Dim ve0 = If(c > 0.0F, mat.Frente, mat.Dorso), ve1 = If(c > 0.0F, mat.Dorso, mat.Frente)
            If c = 0.0F OrElse Not (ve0 OrElse ve1) Then Continue For
            Dim i0 = tris(t * 3), i1 = tris(t * 3 + 1), i2 = tris(t * 3 + 2)
            If Not pl.Arma(q(i0), q(i1), q(i2)) Then Continue For
            For y = Math.Max(0, pl.Y0) To Math.Min(v.H - 1, pl.Y1)
                Dim x0 = 0, x1 = 0
                pl.Renglon(y, x0, x1)
                x0 = Math.Max(0, x0)
                x1 = Math.Min(v.W - 1, x1)
                Dim fila = y * v.W, zr = pl.Z0 + pl.Zy * (y + 0.5) + pl.Zx * 0.5
                If f.Opaca Then
                    For x = x0 To x1
                        Dim z = CSng(zr + pl.Zx * x)
                        If ve0 AndAlso z > z0(fila + x) Then z0(fila + x) = z
                        If ve1 AndAlso -z > z1(fila + x) Then z1(fila + x) = -z
                    Next
                    Continue For
                End If
                For x = x0 To x1
                    Dim z = CSng(zr + pl.Zx * x), px = fila + x
                    Dim va = ve0 AndAlso z > z0(px), vb = ve1 AndAlso -z > z1(px)
                    If Not (va OrElse vb) Then Continue For
                    Dim wb As Single = 0, wc As Single = 0
                    pl.Baricentricas(x + 0.5, y + 0.5, wb, wc)
                    Dim wa = 1.0F - wb - wc
                    Dim uv = f.Malla.Uv(i0) * wa + f.Malla.Uv(i1) * wb + f.Malla.Uv(i2) * wc
                    Dim alfa = f.Malla.AlfaDeVertice(i0) * wa + f.Malla.AlfaDeVertice(i1) * wb + f.Malla.AlfaDeVertice(i2) * wc
                    If f.TodoONada Then
                        If mat.Opacidad(uv.X, uv.Y, alfa, Nothing, v.D) <= 0.0F Then Continue For
                        If va Then z0(px) = z
                        If vb Then z1(px) = -z
                    Else
                        If va Then l.Velos(0).Add(New Velo With {.Pixel = px, .Z = z, .U = uv.X, .V = uv.Y, .Alfa = alfa, .Forma = k})
                        If vb Then l.Velos(1).Add(New Velo With {.Pixel = px, .Z = -z, .U = uv.X, .V = uv.Y, .Alfa = alfa, .Forma = k})
                    End If
                Next
            Next
        Next
    End Sub

    Private Sub Pregunta(k As Integer, q As Vector3(), v As Vista, l As Lienzo)
        Dim f = _formas(k), mat = f.Malla.Material, tris = f.Malla.Tris, pl As Plano = Nothing
        For t = 0 To f.Vistas.Length - 1
            If Not f.SePregunta(t) OrElse (_alcanzaUna AndAlso Volatile.Read(f.Vistas(t)) > 0) Then Continue For
            Dim c = Vector3.Dot(f.Normal(t), v.D)
            If Math.Abs(c) < _senoRasante OrElse c = 0.0F Then Continue For
            If Not pl.Arma(q(tris(t * 3)), q(tris(t * 3 + 1)), q(tris(t * 3 + 2))) Then Continue For
            For s = 0 To 1
                If Not If((c > 0.0F) = (s = 0), mat.Frente, mat.Dorso) Then Continue For
                If Not _alcanzaUna Then Interlocked.Increment(f.Posibles(t))
                If SeVe(k, pl, s, v, l) AndAlso Interlocked.Increment(f.Vistas(t)) = 1 Then Interlocked.Decrement(_sinVer)
            Next
        Next
    End Sub

    Private Function SeVe(k As Integer, ByRef pl As Plano, s As Integer, v As Vista, l As Lienzo) As Boolean
        Dim signo = If(s = 0, 1.0, -1.0), zs = l.Z(s), alguno = False
        For y = pl.Y0 To pl.Y1
            Dim x0 = 0, x1 = 0
            pl.Renglon(y, x0, x1)
            Dim fila = y * v.W, zr = pl.Z0 + pl.Zy * (y + 0.5) + pl.Zx * 0.5
            For x = x0 To x1
                alguno = True
                Dim z = CSng(signo * (zr + pl.Zx * x))
                If z + _sesgo >= zs(fila + x) AndAlso Pasa(k, fila + x, z, s, v, l) Then Return True
            Next
        Next
        If alguno Then Return False
        ' Mas chico que un pixel: su centro contra los cuatro que lo rodean; con que uno lo deje ver, se ve.
        Dim m = (pl.A + pl.B + pl.C) / 3.0F, xm = CInt(Math.Floor(m.X - 0.5F)), ym = CInt(Math.Floor(m.Y - 0.5F)), zm = CSng(signo * m.Z)
        For y = ym To ym + 1
            For x = xm To xm + 1
                If zm + _sesgo >= zs(y * v.W + x) AndAlso Pasa(k, y * v.W + x, zm, s, v, l) Then Return True
            Next
        Next
        Return False
    End Function

    ''' <summary>Pasa todavia luz por lo que hay adelante y no tapa del todo.</summary>
    Private Function Pasa(k As Integer, pixel As Integer, z As Single, s As Integer, v As Vista, l As Lienzo) As Boolean
        Dim i = l.Primero(s)(pixel)
        If i = 0 Then Return True
        Dim velos = l.Velos(s), luz = 1.0F, mio = _formas(k).Malla.Material, haciaLaEscena = If(s = 0, -v.D, v.D)
        For j = i - 1 To velos.Count - 1
            Dim x = velos(j)
            If x.Pixel <> pixel OrElse x.Z <= z + _sesgo Then Exit For
            luz *= 1.0F - _formas(x.Forma).Malla.Material.Opacidad(x.U, x.V, x.Alfa, If(x.Forma = k, Nothing, mio), haciaLaEscena)
            If luz <= _luz Then Return False
        Next
        Return True
    End Function

End Class
