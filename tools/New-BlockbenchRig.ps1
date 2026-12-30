$ErrorActionPreference = 'Stop'

$modelFolder = Join-Path (Split-Path $PSScriptRoot -Parent) 'Content/Models'
[void](New-Item -ItemType Directory -Force -Path $modelFolder)

function New-Uuid {
    [guid]::NewGuid().ToString('D')
}

function Add-Ellipsoid {
    param(
        [string]$Name,
        [float]$X,
        [float]$Y,
        [float]$Z,
        [float]$RadiusX,
        [float]$RadiusY,
        [float]$RadiusZ,
        [int]$Color = 0
    )

    $vertices = [ordered]@{}
    $faces = [ordered]@{}
    $rings = 5
    $segments = 12

    for ($ring = 0; $ring -le $rings; $ring++) {
        $latitude = -[math]::PI / 2 + [math]::PI * $ring / $rings
        $horizontal = [math]::Cos($latitude)
        $vertical = [math]::Sin($latitude)
        for ($segment = 0; $segment -lt $segments; $segment++) {
            $longitude = 2 * [math]::PI * $segment / $segments
            $vertexId = 'v{0}_{1}' -f $ring, $segment
            $vertices[$vertexId] = @(
                [math]::Round($X + $RadiusX * $horizontal * [math]::Cos($longitude), 4),
                [math]::Round($Y + $RadiusY * $vertical, 4),
                [math]::Round($Z + $RadiusZ * $horizontal * [math]::Sin($longitude), 4)
            )
        }
    }

    for ($ring = 0; $ring -lt $rings; $ring++) {
        for ($segment = 0; $segment -lt $segments; $segment++) {
            $next = ($segment + 1) % $segments
            $quad = @(
                "v$($ring)_$($segment)",
                "v$($ring + 1)_$($segment)",
                "v$($ring + 1)_$($next)",
                "v$($ring)_$($next)"
            )
            $faceId = New-Uuid
            $faces[$faceId] = [ordered]@{
                vertices = $quad
                uv = [ordered]@{
                    $quad[0] = @(0, 0)
                    $quad[1] = @(0, 16)
                    $quad[2] = @(16, 16)
                    $quad[3] = @(16, 0)
                }
                texture = $null
            }
        }
    }

    $id = New-Uuid
    return [ordered]@{
        element = [ordered]@{
            name = $Name
            type = 'mesh'
            uuid = $id
            origin = @(0, 0, 0)
            rotation = @(0, 0, 0)
            color = $Color
            vertices = $vertices
            faces = $faces
            render_order = 'default'
            locked = $false
            allow_mirror_modeling = $true
            autouv = 0
        }
        id = $id
    }
}

function Get-PartBone {
    param([string]$Model, [string]$Part)
    if ($Model -like 'Marine_*') {
        if ($Part -match '^left_(thigh|knee|greave|boot)') { return 'leg_left' }
        if ($Part -match '^right_(thigh|knee|greave|boot)') { return 'leg_right' }
        if ($Part -match '^left_(shoulder|upper_arm|forearm|glove)') { return 'arm_left' }
        if ($Part -match '^right_(shoulder|upper_arm|forearm|glove)') { return 'arm_right' }
        if ($Part -match 'helmet|visor') { return 'helmet' }
        if ($Part -match 'powerpack') { return 'pack' }
        return 'torso'
    }
    if ($Model -like 'Alien_*') {
        if ($Part -match 'tail') { return 'tail' }
        if ($Part -match 'head|jaw') { return 'head' }
        if ($Part -match 'left_(attack|pincer|forelimb|hindlimb|foreleg|hindleg|mid_foreleg|forefoot|mid_foot|hindfoot)') { return 'limb_left' }
        if ($Part -match 'right_(attack|pincer|forelimb|hindlimb|foreleg|hindleg|mid_foreleg|forefoot|mid_foot|hindfoot)') { return 'limb_right' }
        if ($Part -match '^left_(attack|foreleg|hindleg|foot|hind_foot)') { return 'limb_left' }
        if ($Part -match '^right_(attack|foreleg|hindleg|foot|hind_foot)') { return 'limb_right' }
        return 'carapace'
    }
    if ($Part -match 'barrel|muzzle|aperture') { return 'barrel' }
    if ($Part -match 'grip') { return 'grip' }
    return 'receiver'
}

function Get-LocatorBone {
    param([string]$Model, [string]$Locator)
    if ($Model -like 'Marine_*') {
        if ($Locator -match 'foot_left') { return 'leg_left' }
        if ($Locator -match 'foot_right') { return 'leg_right' }
        if ($Locator -match 'weapon_secondary|shoulder_left') { return 'arm_left' }
        if ($Locator -match 'weapon_primary|shoulder_right') { return 'arm_right' }
        if ($Locator -match 'backpack') { return 'pack' }
        if ($Locator -match 'weapon_rail') { return 'helmet' }
        return 'torso'
    }
    if ($Model -like 'Alien_*') {
        if ($Locator -match 'tail') { return 'tail' }
        if ($Locator -match 'mouth|attack') { return 'head' }
        if ($Locator -match 'vent|carapace') { return 'carapace' }
        return 'carapace'
    }
    if ($Locator -match 'muzzle') { return 'barrel' }
    if ($Locator -match 'hand') { return 'grip' }
    return 'receiver'
}

function New-Rig {
    param([string]$Name, [string]$Identifier, [object[]]$Parts, [object[]]$Locators, [string]$Description)

    $groups = [System.Collections.Generic.List[object]]::new()
    $elements = [System.Collections.Generic.List[object]]::new()
    $outliner = [System.Collections.Generic.List[object]]::new()
    $boneNames = if ($Name -like 'Marine_*') { @('torso','helmet','arm_left','arm_right','leg_left','leg_right','pack') }
        elseif ($Name -like 'Alien_*') { @('carapace','head','limb_left','limb_right','tail') }
        else { @('receiver','barrel','grip') }
    $boneChildren = [ordered]@{}
    $bonePivots = [ordered]@{}
    foreach ($boneName in $boneNames) {
        $boneChildren[$boneName] = [System.Collections.Generic.List[string]]::new()
        $bonePivots[$boneName] = @(0,0,0)
    }
    if ($Name -like 'Marine_*') {
        $bonePivots.torso = @(0,10,0); $bonePivots.helmet = @(0,24,0); $bonePivots.arm_left = @(-5.35,22,0)
        $bonePivots.arm_right = @(5.35,22,0); $bonePivots.leg_left = @(-2.5,10,0); $bonePivots.leg_right = @(2.5,10,0)
        $bonePivots.pack = @(0,18,3.25)
    } elseif ($Name -like 'Alien_*') {
        if ($Name -like '*Sentinel*') {
            $bonePivots.carapace = @(0,14,0); $bonePivots.head = @(0,12,-7); $bonePivots.limb_left = @(-7.5,7,-3.6)
            $bonePivots.limb_right = @(7.5,7,-3.6); $bonePivots.tail = @(0,4,9)
        } elseif ($Name -like '*Warden*') {
            $bonePivots.carapace = @(0,16,1); $bonePivots.head = @(0,14,-8); $bonePivots.limb_left = @(-8,8,-4.7)
            $bonePivots.limb_right = @(8,8,-4.7); $bonePivots.tail = @(0,6,11)
        } else {
            $bonePivots.carapace = @(0,13,0); $bonePivots.head = @(0,14,-6.5); $bonePivots.limb_left = @(-4.1,7,-3.2)
            $bonePivots.limb_right = @(4.1,7,-3.2); $bonePivots.tail = @(0,4,8.5)
        }
    } else {
        $bonePivots.receiver = @(0,0,-5); $bonePivots.barrel = @(0,0,-9); $bonePivots.grip = @(0,0,0)
    }
    foreach ($part in $Parts) {
        $groupId = New-Uuid
        $children = [System.Collections.Generic.List[string]]::new()
        foreach ($mesh in $part.Meshes) {
            $elements.Add($mesh.element)
            $children.Add($mesh.id)
        }
        $groups.Add([ordered]@{
            uuid = $groupId
            name = $part.Name
            origin = @($part.Pivot[0], $part.Pivot[1], $part.Pivot[2])
            rotation = @(0, 0, 0)
            color = 0
            children = @($children)
            export = $true
            locked = $false
            reset = $false
            shade = $true
            mirror_uv = $false
            visibility = $true
            autouv = 0
            isOpen = $true
        })
        $boneChildren[(Get-PartBone $Name $part.Name)].Add($groupId)
    }
    foreach ($locator in $Locators) {
        $locatorId = New-Uuid
        $groups.Add([ordered]@{
            uuid = $locatorId
            name = $locator.Name
            origin = @($locator.Position[0], $locator.Position[1], $locator.Position[2])
            rotation = @($locator.Rotation[0], $locator.Rotation[1], $locator.Rotation[2])
            color = 5
            children = @()
            export = $true
            locked = $false
            reset = $false
            shade = $false
            mirror_uv = $false
            visibility = $true
            autouv = 0
            isOpen = $false
        })
        $boneChildren[(Get-LocatorBone $Name $locator.Name)].Add($locatorId)
    }
    $rootChildren = [System.Collections.Generic.List[string]]::new()
    foreach ($boneName in $boneNames) {
        $boneId = New-Uuid
        $groups.Add([ordered]@{
            uuid = $boneId
            name = $boneName
            origin = @($bonePivots[$boneName])
            rotation = @(0,0,0)
            color = 0
            children = @($boneChildren[$boneName].ToArray())
            export = $true
            locked = $false
            reset = $false
            shade = $true
            mirror_uv = $false
            visibility = $true
            autouv = 0
            isOpen = $true
        })
        $rootChildren.Add($boneId)
    }
    $rootId = New-Uuid
    $groups.Add([ordered]@{
        uuid = $rootId; name = 'root'; origin = @(0,0,0); rotation = @(0,0,0); color = 0
        children = @($rootChildren.ToArray()); export = $true; locked = $false; reset = $false
        shade = $true; mirror_uv = $false; visibility = $true; autouv = 0; isOpen = $true
    })
    $outliner.Add([ordered]@{ uuid = $rootId; isOpen = $true; children = @($rootChildren.ToArray()) })
    $project = [ordered]@{
        meta = [ordered]@{ format_version = '5.0'; model_format = 'free'; box_uv = $false }
        name = $Name
        model_identifier = $Identifier
        visible_box = @(40, 40, 40)
        resolution = [ordered]@{ width = 128; height = 128 }
        elements = @($elements)
        groups = @($groups)
        outliner = @($outliner)
        textures = @()
        animations = @()
        variable_placeholders = ''
        timeline_setups = @()
        unhandled_root_fields = [ordered]@{}
        description = $Description
    }
    $project | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath (Join-Path $modelFolder "$Name.bbmodel") -Encoding utf8
}

function New-Part {
    param([string]$Name, [float]$X, [float]$Y, [float]$Z, [float]$ScaleX, [float]$ScaleY, [float]$ScaleZ, [int]$Color = 0)
    [ordered]@{
        Name = $Name
        Pivot = @($X, $Y, $Z)
        Meshes = @(Add-Ellipsoid -Name $Name -X $X -Y $Y -Z $Z -RadiusX $ScaleX -RadiusY $ScaleY -RadiusZ $ScaleZ -Color $Color)
    }
}

$marine = @(
    (New-Part 'pelvis_undersuit' 0 10 0 4.2 3.5 3.4 0),
    (New-Part 'lower_back_armor' 0 12.5 2 4.4 2.2 2.6 1),
    (New-Part 'left_thigh_armor' -2.5 7.4 .2 1.9 4.7 2.1 1),
    (New-Part 'right_thigh_armor' 2.5 7.4 .2 1.9 4.7 2.1 1),
    (New-Part 'left_knee_joint' -2.5 3.8 -.5 1.45 1.8 1.7 4),
    (New-Part 'right_knee_joint' 2.5 3.8 -.5 1.45 1.8 1.7 4),
    (New-Part 'left_greave' -2.5 2 .1 1.75 1.8 2.3 1),
    (New-Part 'right_greave' 2.5 2 .1 1.75 1.8 2.3 1),
    (New-Part 'left_boot' -2.5 1 -1.5 1.9 1 3.1 0),
    (New-Part 'right_boot' 2.5 1 -1.5 1.9 1 3.1 0),
    (New-Part 'ribbed_body_suit' 0 17 0 4.4 7 3.25 0),
    (New-Part 'sculpted_chest_plate' 0 20.5 -.7 4.8 3.5 3.5 1),
    (New-Part 'sternum_reinforcement' 0 20.5 -3.35 1.5 2.2 .55 4),
    (New-Part 'left_pectoral_shell' -3.05 20 -2 1.95 2.8 1.4 1),
    (New-Part 'right_pectoral_shell' 3.05 20 -2 1.95 2.8 1.4 1),
    (New-Part 'left_shoulder_pauldron' -5.35 22 0 2.65 2.8 2.8 2),
    (New-Part 'right_shoulder_pauldron' 5.35 22 0 2.65 2.8 2.8 2),
    (New-Part 'left_upper_arm' -6.1 17.3 0 1.65 4.1 1.8 0),
    (New-Part 'right_upper_arm' 6.1 17.3 0 1.65 4.1 1.8 0),
    (New-Part 'left_forearm_guard' -6.8 13.8 -.8 1.85 3.1 2.1 1),
    (New-Part 'right_forearm_guard' 6.8 13.8 -.8 1.85 3.1 2.1 1),
    (New-Part 'left_glove' -7 10.7 -2.8 1.5 1.65 1.6 0),
    (New-Part 'right_glove' 7 10.7 -2.8 1.5 1.65 1.6 0),
    (New-Part 'dorsal_powerpack' 0 18 3.25 3.4 5.2 2.3 2),
    (New-Part 'ventral_helmet_collar' 0 24 0 2.8 1.6 2.1 4),
    (New-Part 'helmet_lower_shell' 0 28 -.2 3.3 3.3 3 0),
    (New-Part 'helmet_crown' 0 31 -.2 2.7 2.3 2.4 1),
    (New-Part 'visor_recess' 0 32.9 -.5 2.35 .35 1.1 2),
    (New-Part 'visor_glass' 0 33.18 -.5 1.95 .18 .82 4),
    (New-Part 'left_helmet_sensor' -2.55 32.5 .35 .62 .55 .9 4),
    (New-Part 'right_helmet_sensor' 2.55 32.5 .35 .62 .55 .9 4)
)
$marineLocators = @(
    @{ Name='mount_weapon_primary'; Position=@(7,11,-2.8); Rotation=@(0,0,0) },
    @{ Name='mount_weapon_secondary'; Position=@(-7,11,-2.8); Rotation=@(0,0,0) },
    @{ Name='mount_weapon_rail'; Position=@(0,32,-.2); Rotation=@(0,0,0) },
    @{ Name='muzzle_weapon'; Position=@(7,11,-16); Rotation=@(0,0,0) },
    @{ Name='mount_backpack'; Position=@(0,18,5); Rotation=@(0,0,0) },
    @{ Name='mount_shoulder_left'; Position=@(-7.4,22,0); Rotation=@(0,0,-7) },
    @{ Name='mount_shoulder_right'; Position=@(7.4,22,0); Rotation=@(0,0,7) },
    @{ Name='mount_utility_belt'; Position=@(0,10,2.7); Rotation=@(0,0,0) },
    @{ Name='fx_foot_left'; Position=@(-2.5,.2,-2); Rotation=@(0,0,0) },
    @{ Name='fx_foot_right'; Position=@(2.5,.2,-2); Rotation=@(0,0,0) },
    @{ Name='hit_center'; Position=@(0,17,0); Rotation=@(0,0,0) }
)
New-Rig 'Marine_01' 'voidrelay:marine_01' $marine $marineLocators 'Upright volumetric low-poly marine. Ground plane is XZ, positive Y is body height, forward is -Z.'

# The five alien projects are generated by New-BlockbenchAlienRoster.mjs.

$weaponDesigns = @(
    @{ Name='PulsePistol'; Receiver=1.5; Barrel=.48; Body=1.45; Detail=4 },
    @{ Name='BurstSMG'; Receiver=2.15; Barrel=.7; Body=1.75; Detail=2 },
    @{ Name='Scattergun'; Receiver=2.75; Barrel=1.05; Body=2.35; Detail=1 },
    @{ Name='RailLance'; Receiver=1.75; Barrel=.65; Body=2.6; Detail=5 },
    @{ Name='FlameProjector'; Receiver=2.4; Barrel=1.4; Body=2.2; Detail=3 },
    @{ Name='ArcCoil'; Receiver=2.0; Barrel=.8; Body=2.0; Detail=5 },
    @{ Name='Starbreaker'; Receiver=3.2; Barrel=1.15; Body=2.7; Detail=4 },
    @{ Name='SporeLauncher'; Receiver=3.05; Barrel=1.35; Body=2.6; Detail=3 }
)

foreach ($weapon in $weaponDesigns) {
    $weaponParts = @(
        (New-Part 'receiver_housing' 0 0 -5 $weapon.Body 1.05 4.9 0),
        (New-Part 'front_barrel_shroud' 0 0 -9.1 $weapon.Receiver .88 2.15 $weapon.Detail),
        (New-Part 'muzzle_crown' 0 0 -11.25 $weapon.Barrel .82 1.1 4),
        (New-Part 'barrel_aperture' 0 0 -12.3 ($weapon.Barrel * .64) .38 .35 0),
        (New-Part 'grip_neck' 0 -1.05 -1.6 ($weapon.Receiver * .63) .72 1.7 1),
        (New-Part 'grip_end' 0 -1.55 -.2 ($weapon.Receiver * .83) .7 .9 0),
        (New-Part 'left_receiver_cheek' (-$weapon.Body * .66) 0 -5 .72 .95 2.8 $weapon.Detail),
        (New-Part 'right_receiver_cheek' ($weapon.Body * .66) 0 -5 .72 .95 2.8 $weapon.Detail),
        (New-Part 'power_cell' 0 1.25 -3 .88 .65 1.7 5),
        (New-Part 'optic_housing' 0 1.32 -6.1 .76 .68 1.05 2),
        (New-Part 'optic_lens' 0 1.55 -6.35 .42 .17 .45 5)
    )
    $weaponLocators = @(
        @{ Name='mount_hand'; Position=@(0,0,0); Rotation=@(0,0,0) },
        @{ Name='muzzle_weapon'; Position=@(0,0,-12.5); Rotation=@(0,0,0) },
        @{ Name='mount_scope'; Position=@(0,1.8,-6.1); Rotation=@(0,0,0) },
        @{ Name='mount_underbarrel'; Position=@(0,-1,-7); Rotation=@(180,0,0) },
        @{ Name='mount_left_rail'; Position=@(-$weapon.Body,0,-5); Rotation=@(0,0,-90) },
        @{ Name='mount_right_rail'; Position=@($weapon.Body,0,-5); Rotation=@(0,0,90) }
    )
    $weaponModel = "Weapon_$($weapon.Name)_01"
    New-Rig $weaponModel "voidrelay:weapon_$($weapon.Name.ToLowerInvariant())" $weaponParts $weaponLocators "Sculpted three-dimensional $($weapon.Name) model. Forward is -Z. Mount locators use the shared model standard."
}

Write-Output 'Created volumetric marine and eight separate weapon projects.'


