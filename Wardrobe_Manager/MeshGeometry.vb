' Version Uploaded of Wardrobe 3.2.0
Imports OpenTK.Mathematics

''' <summary>Cuentas de geometria de una malla de la herramienta de capas: soldadura de costura, normales geometricas y
''' el test de rayo. ⛔ La normal es la de la SUPERFICIE, nunca el canal de normales del NIF: ese
''' es dato de sombreado (falta en las formas model-space de SSE, es arbitrario en FO4 MSN), asi que todo esto da lo mismo con y sin
''' MSN, en los dos juegos.</summary>
Friend Module MeshGeometry

    ''' <summary>Representante del grupo de costura de cada vertice: el SortingMatcher de nifly
    ''' (RecalcTBN.ConstruyeGruposDeCostura) sobre las posiciones de la geometria, las mismas con que el TBN agrupa sus
    ''' costuras. Sin gemelos, el propio vertice.</summary>
    Friend Function Soldadura(mesh As PreviewModel.RenderableMesh) As Integer()
        Dim loc = mesh.MeshData.Meshgeometry.Vertices
        Dim n = loc.Length
        Dim grupoDe() As Integer = Nothing
        Dim grupos = RecalcTBN.ConstruyeGruposDeCostura(loc, n, grupoDe)
        Dim r(n - 1) As Integer
        For v = 0 To n - 1
            r(v) = If(grupoDe(v) >= 0, grupos(grupoDe(v))(0), v)
        Next
        Return r
    End Function

    ''' <summary>Normal unitaria (v1-v0)x(v2-v0); cero en un triangulo degenerado.</summary>
    Friend Function NormalDeCara(v0 As Vector3, v1 As Vector3, v2 As Vector3) As Vector3
        Dim n = Vector3.Cross(v1 - v0, v2 - v0)
        Dim l = n.Length
        Return If(l > 0.0F, n / l, Vector3.Zero)
    End Function

    ''' <summary>Suma a cada esquina (por su representante de costura) la normal de la cara por el angulo interior en ella
    ''' (Thurmer &amp; Wuthrich 1998).</summary>
    Friend Sub AcumulaNormal(acumulada As Vector3(), v0 As Vector3, v1 As Vector3, v2 As Vector3, w0 As Integer, w1 As Integer, w2 As Integer, n As Vector3)
        If n = Vector3.Zero Then Return
        acumulada(w0) += n * AnguloEn(v0, v1, v2)
        acumulada(w1) += n * AnguloEn(v1, v2, v0)
        acumulada(w2) += n * AnguloEn(v2, v0, v1)
    End Sub

    ''' <summary>Angulo interior en <paramref name="p"/> del triangulo (p, a, b), con atan2 (estable en angulos chicos).</summary>
    Friend Function AnguloEn(p As Vector3, a As Vector3, b As Vector3) As Single
        Dim e1 = a - p
        Dim e2 = b - p
        Return CSng(Math.Atan2(Vector3.Cross(e1, e2).Length, Vector3.Dot(e1, e2)))
    End Function

    ''' <summary>Una recta lista para probarla contra triangulos con el test ESTANCO de Woop, Benthin y Wald 2013 ("Watertight Ray/Triangle Intersection", JCGT 2(1)).
    ''' Sin epsilon: las funciones de arista se calculan igual para los dos triangulos que comparten una arista y el cero se acepta, asi que la arista es de los dos (con
    ''' recalculo en doble cuando una da exactamente 0) y ningun rayo se cuela por una costura. Las dos caras.</summary>
    Friend Structure Recta
        Private ReadOnly _o As Vector3
        Private ReadOnly _kx, _ky, _kz As Integer
        Private ReadOnly _sx, _sy, _sz As Single

        Public Sub New(origen As Vector3, direccion As Vector3)
            _o = origen
            If Math.Abs(direccion.Y) > Math.Abs(direccion.X) Then _kz = 1
            If Math.Abs(direccion.Z) > Math.Abs(If(_kz = 0, direccion.X, direccion.Y)) Then _kz = 2
            _kx = If(_kz = 2, 0, _kz + 1)
            _ky = If(_kx = 2, 0, _kx + 1)
            Dim z = Eje(direccion, _kz)
            If z < 0.0F Then
                Dim k = _kx
                _kx = _ky
                _ky = k
            End If
            _sx = Eje(direccion, _kx) / z
            _sy = Eje(direccion, _ky) / z
            _sz = 1.0F / z
        End Sub

        Private Shared Function Eje(v As Vector3, k As Integer) As Single
            Return If(k = 0, v.X, If(k = 1, v.Y, v.Z))
        End Function

        ''' <param name="t">Donde la cruza: origen + direccion·t (tambien para atras).</param>
        ''' <param name="w">Los pesos de los tres vertices.</param>
        Public Function Cruza(v0 As Vector3, v1 As Vector3, v2 As Vector3, ByRef t As Single, ByRef w As Vector3) As Boolean
            Dim a = v0 - _o, b = v1 - _o, c = v2 - _o, az = Eje(a, _kz), bz = Eje(b, _kz), cz = Eje(c, _kz)
            Dim ax = Eje(a, _kx) - _sx * az, ay = Eje(a, _ky) - _sy * az, bx = Eje(b, _kx) - _sx * bz, by = Eje(b, _ky) - _sy * bz, cx = Eje(c, _kx) - _sx * cz, cy = Eje(c, _ky) - _sy * cz
            Dim u = cx * by - cy * bx, v = ax * cy - ay * cx, x = bx * ay - by * ax
            If u = 0.0F OrElse v = 0.0F OrElse x = 0.0F Then
                u = CSng(CDbl(cx) * by - CDbl(cy) * bx)
                v = CSng(CDbl(ax) * cy - CDbl(ay) * cx)
                x = CSng(CDbl(bx) * ay - CDbl(by) * ax)
            End If
            If (u < 0.0F OrElse v < 0.0F OrElse x < 0.0F) AndAlso (u > 0.0F OrElse v > 0.0F OrElse x > 0.0F) Then Return False
            Dim det = u + v + x
            If det = 0.0F Then Return False
            w = New Vector3(u, v, x) / det
            t = (w.X * az + w.Y * bz + w.Z * cz) * _sz
            Return True
        End Function
    End Structure

    Friend Function ToV3(v As Vector3d) As Vector3
        Return New Vector3(CSng(v.X), CSng(v.Y), CSng(v.Z))
    End Function

End Module
