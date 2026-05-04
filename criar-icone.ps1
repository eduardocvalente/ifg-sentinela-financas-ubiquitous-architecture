# Gera app.ico com o logo Sentinela Finance (escudo + grafico + olho) em 16/32/48/256 px.
# Uso: .\criar-icone.ps1 -OutputPath "caminho\app.ico"
#      Sem -OutputPath: gera em todos os projetos src\*\app.ico

param([string]$OutputPath = '')

Add-Type -AssemblyName System.Drawing

function New-LogoBitmap([int]$sz) {
    $bmp = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode   = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    [float]$pad = [float]($sz * 0.05)
    [float]$eff = [float]($sz * 0.90)
    [float]$cx  = [float]($sz / 2.0)

    # ── Escudo (hexagono estilizado — forma da logo) ──────────────────
    $shield = [System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new($cx,                         $pad),
        [System.Drawing.PointF]::new([float]($pad + $eff),        [float]($pad + $eff * 0.15)),
        [System.Drawing.PointF]::new([float]($pad + $eff),        [float]($pad + $eff * 0.61)),
        [System.Drawing.PointF]::new($cx,                         [float]($pad + $eff)),
        [System.Drawing.PointF]::new($pad,                        [float]($pad + $eff * 0.61)),
        [System.Drawing.PointF]::new($pad,                        [float]($pad + $eff * 0.15))
    )
    $fillBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 15,  23,  42))
    $borderPen = New-Object System.Drawing.Pen(
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248),
        [float][Math]::Max(1.0, $sz * 0.055)
    )
    $g.FillPolygon($fillBrush, $shield)
    $g.DrawPolygon($borderPen, $shield)

    # ── Grafico de linha (verde) — apenas 32 px+ ─────────────────────
    if ($sz -ge 32) {
        [float]$y0  = [float]($pad + $eff * 0.36)
        [float]$x1  = [float]($pad + $eff * 0.13)
        [float]$x2  = [float]($pad + $eff * 0.87)
        [float]$rng = [float]($eff * 0.18)
        [float]$cw  = [float]($x2 - $x1)
        $cpts = [System.Drawing.PointF[]]@(
            [System.Drawing.PointF]::new($x1,                          [float]($y0 + $rng * 0.55)),
            [System.Drawing.PointF]::new([float]($x1 + $cw * 0.17),   [float]($y0 + $rng * 0.15)),
            [System.Drawing.PointF]::new([float]($x1 + $cw * 0.33),   [float]($y0 + $rng * 0.42)),
            [System.Drawing.PointF]::new([float]($x1 + $cw * 0.50),   [float]($y0 - $rng * 0.05)),
            [System.Drawing.PointF]::new([float]($x1 + $cw * 0.67),   [float]($y0 + $rng * 0.12)),
            [System.Drawing.PointF]::new([float]($x1 + $cw * 0.83),   [float]($y0 - $rng * 0.08)),
            [System.Drawing.PointF]::new($x2,                          [float]($y0 - $rng * 0.38))
        )
        $cp = New-Object System.Drawing.Pen(
            [System.Drawing.Color]::FromArgb(255, 52, 211, 153),
            [float][Math]::Max(1.0, $sz * 0.04)
        )
        $g.DrawLines($cp, $cpts)
        $cp.Dispose()
    }

    # ── Olho (azul) — contorno + iris + pupila ───────────────────────
    [float]$ey  = [float]($pad + $eff * 0.67)
    [float]$erx = [float]($eff * 0.19)
    [float]$ery = [float]($eff * 0.085)
    $ep = New-Object System.Drawing.Pen(
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248),
        [float][Math]::Max(1.0, $sz * 0.04)
    )
    $g.DrawEllipse($ep, [float]($cx - $erx), [float]($ey - $ery), [float]($erx * 2), [float]($ery * 2))
    $ep.Dispose()

    [float]$ir = [float][Math]::Max(1.5, $eff * 0.065)
    $ib = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 56, 189, 248))
    $g.FillEllipse($ib, [float]($cx - $ir), [float]($ey - $ir), [float]($ir * 2), [float]($ir * 2))
    $ib.Dispose()

    [float]$pr = [float][Math]::Max(0.8, $eff * 0.032)
    $pb = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 15, 23, 42))
    $g.FillEllipse($pb, [float]($cx - $pr), [float]($ey - $pr), [float]($pr * 2), [float]($pr * 2))
    $pb.Dispose()

    $fillBrush.Dispose(); $borderPen.Dispose(); $g.Dispose()
    return $bmp
}

function Export-Ico([string]$Path) {
    $sizes = @(16, 32, 48, 256)
    $pngs  = [byte[][]]::new($sizes.Count)

    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $bmp = New-LogoBitmap $sizes[$i]
        $ms  = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose()
        $pngs[$i] = $ms.ToArray()
        $ms.Dispose()
    }

    $n      = $sizes.Count
    $offset = [int](6 + 16 * $n)
    $ico    = New-Object System.IO.MemoryStream
    $bw     = New-Object System.IO.BinaryWriter($ico)

    # ICO header
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$n)

    # Directory entries
    for ($i = 0; $i -lt $n; $i++) {
        $d = $sizes[$i]
        $bw.Write([byte]$(if ($d -ge 256) { 0 } else { $d }))
        $bw.Write([byte]$(if ($d -ge 256) { 0 } else { $d }))
        $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32)
        $bw.Write([uint32]$pngs[$i].Length)
        $bw.Write([uint32]$offset)
        $offset += $pngs[$i].Length
    }

    # Dados das imagens (PNG — suportado por Windows Vista+)
    foreach ($png in $pngs) { $bw.Write($png) }

    $bw.Flush()
    $dir = Split-Path $Path -Parent
    if ($dir -and -not (Test-Path $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    [System.IO.File]::WriteAllBytes($Path, $ico.ToArray())
    $bw.Dispose(); $ico.Dispose()

    Write-Host "  [OK] Icone gerado: $Path" -ForegroundColor Green
}

# ── Execucao ──────────────────────────────────────────────────────────
if ($OutputPath) {
    Export-Ico $OutputPath
} else {
    $root = $PSScriptRoot
    @(
        "$root\src\sentinela-finance.painel\app.ico",
        "$root\src\sentinela-finance.setup\app.ico",
        "$root\src\sentinela-finance.worker\app.ico"
    ) | ForEach-Object { Export-Ico $_ }
}
