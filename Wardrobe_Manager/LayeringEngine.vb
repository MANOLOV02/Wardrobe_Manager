' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics
Imports System.Threading
Imports System.Threading.Tasks

''' <summary>
''' Las cuentas de la herramienta de capas, sobre datos (<see cref="LayerMesh"/>) y sin la ventana ni la placa. Trabaja con las formas del proyecto y la
''' capa que el usuario le puso a cada una: no sabe cual es un cuerpo ni una bota.
'''
''' <para>1) De la capa de mas afuera a la de mas adentro, lo que quedo cruzado con una de encima pasa por debajo de ella, que ya esta en su lugar
''' (<see cref="GarmentTuck"/>), y si se pide se mueve con ellas (<see cref="Acompana"/>). 2) De una sola vez y sobre ESE resultado, que triangulos no se ven desde
''' ningun lado (<see cref="OutsideVisibility"/>): sacar uno que no se ve no descubre nada. 3) Lo que no se ve se marca para sacar, con un margen.</para>
'''
''' <para><b>Sin huecos</b>: el zap borra un triangulo si CUALQUIERA de sus tres vertices esta zapeado (<c>Render.EnsureZapIndexBuffer</c>,
''' <c>MorphingHelper.RemoveZaps</c>). Se marca un vertice solo si TODOS sus triangulos estan ocultos: lo borrado es siempre parte de lo oculto.</para>
''' </summary>
Public NotInheritable Class LayeringEngine

    ''' <summary>Los numeros de la cuenta, cada uno con el suyo de fabrica. Una clase, y con propiedades: se guardan con las demas opciones
    ''' (<see cref="LayeringOptions"/>), y el que falte en el archivo queda como de fabrica.</summary>
    Public NotInheritable Class Ajustes
        ''' <summary>Desde cuantas direcciones se mira.</summary>
        Public Property Direcciones As Integer = 1024
        ''' <summary>La abertura mas chica que se busca, en unidades NIF.</summary>
        Public Property Abertura As Single = 0.1F
        ''' <summary>Fraccion de las vistas en que un triangulo tiene que estar tapado para darlo por oculto (0,5–1,0). 1,0 = en todas.</summary>
        Public Property Umbral As Single = 1.0F
        ''' <summary>Luz que todavia pasa a partir de la cual cuenta como tapado. ⛔ Criterio del usuario (19-oct-2026, r19e-02), no ley del motor: lo
        ''' que deja pasar CADA capa sale de la ley (EngineCoverage.Transmittance).</summary>
        Public Property Luz As Single = 0.15F
        ''' <summary>Grados: de mas de costado que esto un triangulo no se considera visto.</summary>
        Public Property Rasante As Single
        ''' <summary>Distancia minima, a lo largo de la normal, a la que tiene que estar lo que tapa. 0 = apagado.</summary>
        Public Property Holgura As Single
        ''' <summary>Lo que tapa tiene que estar al menos asi de adelante para tapar.</summary>
        Public Property Sesgo As Single = 0.01F
        ''' <summary>Anillos que se dejan sin sacar en el borde de lo oculto, ademas de la regla que evita los huecos.</summary>
        Public Property Margen As Integer = 1
        ''' <summary>Cuanto por debajo de la prenda de encima queda lo que se mete, en unidades NIF.</summary>
        Public Property Separacion As Single = 0.1F
        ''' <summary>A que distancia de donde se corre la tela deja de correrse, en unidades NIF: mas largo, se angosta mas de a poco.</summary>
        Public Property Extension As Single = 4.0F
        ''' <summary>Hasta cuantos grados de diferencia una tela esta al frente de la otra, y no al costado (45: mira mas para el frente que para el costado). Mas alla no esta encima, lo atraviesa: una pierna en la
        ''' boca de una bota.</summary>
        Public Property Angulo As Single = 45.0F
        ''' <summary>Hasta que grosor dos caras espalda con espalda son la misma tela doble (tela y forro), en unidades NIF. 0 = no hay forros.</summary>
        Public Property Grosor As Single = 1.0F
        ''' <summary>Una pieza que no esta cosida al resto acompana a la tela de su capa en la que se apoya.</summary>
        Public Property Pegadas As Boolean
        ''' <summary>Hasta cuantas veces se baja y se vuelve a mirar.</summary>
        Public Property Vueltas As Integer = 30
        ''' <summary>En cada vuelta, hasta cuantas pasadas para que la bajada y la forma de la tela se pongan de acuerdo.</summary>
        Public Property Pasadas As Integer = 200

        Public Shared Function PorDefecto() As Ajustes
            Return New Ajustes
        End Function

        ''' <summary>Otros, con los mismos numeros.</summary>
        Friend Function Copia() As Ajustes
            Return DirectCast(MemberwiseClone(), Ajustes)
        End Function
    End Class

    Friend NotInheritable Class Forma
        Public Malla As LayerMesh
        ''' <summary>Mayor = mas afuera. Las de una misma capa se tapan entre si, pero ninguna va «encima» de la otra.</summary>
        Public Capa As Integer
        Public Cambia As Boolean
        Public Tapa As Boolean

        ' ── El resultado ──
        ''' <summary>La prenda como queda, con todos sus vertices (tambien los que se sacan).</summary>
        Public Quedo As LayerMesh
        ''' <summary>Los vertices que se sacan.</summary>
        Public Zap As New HashSet(Of Integer)
        ''' <summary>Los triangulos que siguen cruzados con alguna prenda de encima: la herramienta no los pudo meter.</summary>
        Public Asoman As New HashSet(Of Integer)
        Public TriangulosOcultos, TrasTopologia As Integer
        ''' <summary>Se llego al limite de vueltas y todavia quedaba algo cruzado.</summary>
        Public SeCorto As Boolean
        ''' <summary>La cuenta de como se corre la tela se corto antes de cerrar: puede quedar mas deformada de lo que hace falta.</summary>
        Public NoCerro As Boolean
    End Class

    ''' <param name="meter">Lo que asoma a traves de una forma de encima pasa por debajo de ella.</param>
    ''' <param name="pesos">Lo que paso por debajo se mueve con la tela que lo tapa.</param>
    ''' <param name="ocultar">Buscar lo que no se ve.</param>
    Friend Shared Sub Calcula(formas As IList(Of Forma), a As Ajustes, meter As Boolean, pesos As Boolean, ocultar As Boolean, avisa As Action(Of Integer), ct As CancellationToken)
        For Each f In formas
            f.Quedo = f.Malla
        Next
        If meter Then MeteTodo(formas, a, pesos, ct)
        If Not ocultar Then Return
        Dim vistas = formas.Select(Function(f) New OutsideVisibility.Forma With {.Malla = f.Malla, .Pos = f.Quedo.Pos, .Cambia = f.Cambia, .Tapa = f.Tapa}).ToList()
        OutsideVisibility.Mira(vistas, a.Direcciones, a.Abertura, a.Sesgo, a.Rasante, a.Luz, a.Umbral >= 1.0F, avisa, ct)
        Dim cerca = If(a.Holgura > 0.0F, New ClothSurface(formas.Where(Function(f) f.Tapa).Select(Function(f) f.Quedo)), Nothing)
        For k = 0 To formas.Count - 1
            If formas(k).Cambia Then Decide(formas(k), vistas(k), cerca, a)
        Next
    End Sub

    Private Shared Sub MeteTodo(formas As IList(Of Forma), a As Ajustes, pesos As Boolean, ct As CancellationToken)
        Dim encima As New List(Of GarmentTuck.Encima), tapan As New List(Of LayerMesh)
        For Each nivel In formas.Select(Function(f) f.Capa).Distinct().OrderByDescending(Function(c) c)
            Dim suyas = formas.Where(Function(f) f.Capa = nivel).ToList(), capa = suyas.Where(Function(f) f.Cambia).ToList()
            Dim propia As GarmentTuck.Encima = Nothing
            If capa.Count > 0 AndAlso encima.Count > 0 Then
                Dim quedo = GarmentTuck.Mete(capa.Select(Function(f) f.Malla).ToList(), encima, a, ct, propia), tela = If(pesos, New ClothSurface(tapan), Nothing)
                For i = 0 To capa.Count - 1
                    Dim f = capa(i)
                    f.Asoman = quedo(i).Asoman
                    f.SeCorto = quedo(i).SeCorto
                    f.NoCerro = quedo(i).NoCerro
                    ' No se movio nada: es la misma.
                    If quedo(i).Pos.AsSpan().SequenceEqual(f.Malla.Pos) AndAlso Array.TrueForAll(quedo(i).Acompana, Function(x) x <= 0.0F) Then Continue For
                    f.Quedo = f.Malla.Con(quedo(i).Pos, f.Malla.Dibujado, If(pesos, Acompana(f.Malla, quedo(i), tela), f.Malla.Pesos))
                Next
            End If
            ' Ya esta como va a quedar: es una mas de las de encima para las que siguen.
            Dim quietas = suyas.Where(Function(f) f.Tapa).Select(Function(f) f.Quedo).ToList()
            If quietas.Count = 0 Then Continue For
            encima.Add(If(propia IsNot Nothing AndAlso propia.Mallas.SequenceEqual(quietas), propia, New GarmentTuck.Encima(quietas, a, GarmentTuck.Direcciones(a), ct)))
            tapan.AddRange(quietas)
        Next
    End Sub

    ''' <summary>Los pesos de una prenda que paso por debajo de otra: lo que se metio, los del punto de la tela que tiene mas cerca; lo que eso arrastro, una mezcla de
    ''' esos y los suyos.</summary>
    Private Shared Function Acompana(m As LayerMesh, quedo As GarmentTuck.Resultado, tela As ClothSurface) As List(Of (Hueso As String, Peso As Single))()
        Dim r = CType(m.Pesos.Clone(), List(Of (Hueso As String, Peso As Single))())
        Parallel.For(0, r.Length,
            Sub(v)
                Dim cuanto = quedo.Acompana(v), suyos = m.Pesos(m.Soldado(v))
                If cuanto <= 0.0F OrElse suyos Is Nothing Then Return
                Dim q, n, w As Vector3, otra As LayerMesh = Nothing, cara = tela.MasCercanoCara(quedo.Pos(m.Soldado(v)), q, n, w, otra)
                If cara < 0 Then Return
                Dim suma As New Dictionary(Of String, Single)(StringComparer.OrdinalIgnoreCase)
                For Each x In suyos
                    suma(x.Hueso) = suma.GetValueOrDefault(x.Hueso) + x.Peso * (1.0F - cuanto)
                Next
                For i = 0 To 2
                    For Each x In If(otra.Pesos(otra.Tris(cara * 3 + i)), New List(Of (Hueso As String, Peso As Single)))
                        suma(x.Hueso) = suma.GetValueOrDefault(x.Hueso) + x.Peso * cuanto * w(i)
                    Next
                Next
                ' La que tapa puede no tener pesos ahi: quedan los suyos.
                Dim todo = suma.Values.Sum(), nuevos = suma.Where(Function(x) x.Value > 0.0F).Select(Function(x) (x.Key, x.Value / todo)).ToList()
                If nuevos.Count > 0 Then r(v) = nuevos
            End Sub)
        Return r
    End Function

    ''' <summary>De los triangulos ocultos a los vertices que se sacan. Se decide por punto soldado: los gemelos de costura son uno.</summary>
    Private Shared Sub Decide(f As Forma, vista As OutsideVisibility.Forma, cerca As ClothSurface, a As Ajustes)
        Dim m = f.Quedo, n = m.Pos.Length, nt = m.Tris.Length \ 3, s = m.Soldado
        Dim oculto(nt - 1) As Boolean
        For t = 0 To nt - 1
            If Not m.EstaDibujado(t) Then Continue For
            oculto(t) = If(a.Umbral >= 1.0F, vista.Vistas(t) = 0, vista.Vistas(t) <= (1.0F - a.Umbral) * vista.Posibles(t))
        Next
        If cerca IsNot Nothing Then QuitaLoPegado(m, oculto, cerca, a)
        f.TriangulosOcultos = oculto.Count(Function(x) x)

        Dim tocado(n - 1) As Boolean, seQueda(n - 1) As Boolean, saca(n - 1) As Boolean
        For t = 0 To nt - 1
            If Not m.EstaDibujado(t) Then Continue For
            For i = 0 To 2
                tocado(s(m.Tris(t * 3 + i))) = True
                If Not oculto(t) Then seQueda(s(m.Tris(t * 3 + i))) = True
            Next
        Next
        For v = 0 To n - 1
            saca(v) = tocado(v) AndAlso Not seQueda(v)
        Next
        f.TrasTopologia = Enumerable.Range(0, n).Count(Function(v) saca(s(v)))
        For anillo = 1 To a.Margen
            Dim borde(n - 1) As Boolean
            For t = 0 To nt - 1
                Dim i0 = s(m.Tris(t * 3)), i1 = s(m.Tris(t * 3 + 1)), i2 = s(m.Tris(t * 3 + 2))
                If Not m.EstaDibujado(t) OrElse (saca(i0) AndAlso saca(i1) AndAlso saca(i2)) Then Continue For
                borde(i0) = True
                borde(i1) = True
                borde(i2) = True
            Next
            For v = 0 To n - 1
                If borde(v) Then saca(v) = False
            Next
        Next
        For v = 0 To n - 1
            If saca(s(v)) Then f.Zap.Add(v)
        Next
    End Sub

    ''' <summary>La holgura pedida: lo que tapa a menos de eso, a lo largo de la normal, no alcanza.</summary>
    Private Shared Sub QuitaLoPegado(m As LayerMesh, oculto As Boolean(), cerca As ClothSurface, a As Ajustes)
        Dim normal(m.Pos.Length - 1) As Vector3
        For t = 0 To oculto.Length - 1
            If Not m.EstaDibujado(t) Then Continue For
            Dim i0 = m.Tris(t * 3), i1 = m.Tris(t * 3 + 1), i2 = m.Tris(t * 3 + 2)
            MeshGeometry.AcumulaNormal(normal, m.Pos(i0), m.Pos(i1), m.Pos(i2), m.Soldado(i0), m.Soldado(i1), m.Soldado(i2), MeshGeometry.NormalDeCara(m.Pos(i0), m.Pos(i1), m.Pos(i2)))
        Next
        Dim pegado(m.Pos.Length - 1) As Boolean
        Parallel.For(0, m.Pos.Length,
            Sub(v)
                If m.Soldado(v) <> v OrElse normal(v) = Vector3.Zero Then Return
                pegado(v) = Not cerca.DejaPasar(m.Pos(v), Vector3.Normalize(normal(v)), 0.0F, a.Holgura, a.Luz, m, -1,
                    Function(o, t) o Is m AndAlso (m.Soldado(m.Tris(t * 3)) = v OrElse m.Soldado(m.Tris(t * 3 + 1)) = v OrElse m.Soldado(m.Tris(t * 3 + 2)) = v))
            End Sub)
        For t = 0 To oculto.Length - 1
            If pegado(m.Soldado(m.Tris(t * 3))) OrElse pegado(m.Soldado(m.Tris(t * 3 + 1))) OrElse pegado(m.Soldado(m.Tris(t * 3 + 2))) Then oculto(t) = False
        Next
    End Sub

End Class
