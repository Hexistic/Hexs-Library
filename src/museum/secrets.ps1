# Checks secrets.txt and writes secrets.tsv, the table the program carries.
# Every "proof" has to be found word for word in the article it names. Articles are kept in -Wiki, one file each: "@@title<tab>languages<tab>revision", then the plain text.
param([Parameter(Mandatory)][string]$Wiki)
$ErrorActionPreference='Stop'; $here=Split-Path -Parent $MyInvocation.MyCommand.Path; $bad=0
function Say-Bad($t){ $script:bad++; "!! $t" }
$known=@{}
foreach($l in [IO.File]::ReadAllLines("$here\characters.tsv")){ $p=$l.Split("`t"); if($p[0] -eq 'G'){ $known[$p[1].ToLower()]=@{date=$p[2];sys=$p[3];dev=$p[4];pub=$p[5]} } }
foreach($l in [IO.File]::ReadAllLines("$here\museum.tsv")){ $p=$l.Split("`t"); if($p[0] -eq 'G' -and -not $known[$p[2].ToLower()]){ $known[$p[2].ToLower()]=@{date=$p[3];sys=$p[5];dev=$p[6];pub=$p[7]} } }
$art=@{}
function Get-Article($t){
  if($art[$t]){return $art[$t]}
  $f="$Wiki\"+($t -replace '[\\/:*?"<>|]','_')+'.txt'; if(-not (Test-Path -LiteralPath $f)){return $null}
  $x=[IO.File]::ReadAllText($f); $i=$x.IndexOf("`n"); $h=$x.Substring(2,$i-2).Split("`t"); $art[$t]=@{title=$h[0];langs=[int]$h[1];text=($x.Substring($i) -replace '\s+',' ')}; return $art[$t]
}
$games=New-Object Collections.ArrayList; $list=New-Object Collections.ArrayList; $g=$null; $s=$null; $ids=@{}
$cats='egg','who','level','unlock','item','dev','nod','end','rare','glitch'
$sys='gb gbc gba nds 3ds gc wii wiiu nes snes n64 md sms gg saturn dc ps1 ps2 psp pce a26 a78 ws vb zx cpc c64 msx sg1000 arcade'.Split(' ')
foreach($line in [IO.File]::ReadAllLines("$here\secrets.txt")){
  if(!$line.Trim() -or $line[0] -eq '#'){continue}
  $c=$line.IndexOf(':'); $k=$line.Substring(0,$c); $v=$line.Substring($c+1).Trim()
  if($v.Contains("`t")){Say-Bad "a tab in: $line"}
  if($k -eq 'game'){
    $p=@($v.Split('|')|%{$_.Trim()}); $a=Get-Article $p[1]; if(!$a){Say-Bad "$($p[0]): no article '$($p[1])'";$a=@{title=$p[1];langs=0;text=''}}
    $arts=@(@($p[1],$a.title)+@("$($p[2])".Split(';'))|?{$_}|select -Unique); $i=$null; foreach($n in $arts){ if($known[$n.ToLower()]){$i=$known[$n.ToLower()];break} }
    if(!$i){$i=@{date='';sys='';dev='';pub=''}}
    $o=@{date=$p[4];sys=$p[5];dev=$p[6];pub=$p[7]}; foreach($n in 'date','sys','dev','pub'){ if(!$o[$n]){$o[$n]=$i[$n]} }
    foreach($n in 'date','sys','dev'){ if(!$o[$n]){Say-Bad "$($p[0]): $n is not known"} }
    $o.sys=(@($o.sys.Split(',')|?{$sys -contains $_}) -join ',')
    $g=@{key=$p[0];title=($p[1] -replace ' \(((\d{4} |arcade |NES |)(video )?game|urban legend)\)$','');arts=$arts;names=$p[3];langs=$a.langs}+$o; [void]$games.Add($g); $s=$null
  } elseif($k -eq 'secret'){
    $p=@($v.Split('|')|%{$_.Trim()}); $s=@{id=$p[0];g=$g;cat=$p[1];sure=$p[2];sp=$p[3];name=$p[4];src=@();n=0;odds='';on='';where='';tease='';desc='';found=''}; [void]$list.Add($s)
    if($ids[$s.id]){Say-Bad "$($s.id) twice"}; $ids[$s.id]=1; if($cats -notcontains $s.cat){Say-Bad "$($s.id): category $($s.cat)"}; if('C','R','D' -notcontains $s.sure -or '0','1' -notcontains $s.sp){Say-Bad "$($s.id): $v"}
  } elseif($k -eq 'src'){
    $p=@($v.Split('|')|%{$_.Trim()}); if($p.Count -gt 1){$t=$p[0].Split('#')[0];$u=$p[1]}else{$t,$h=$v.Split('#',2);$u='https://en.wikipedia.org/wiki/'+[Uri]::EscapeDataString($t.Replace(' ','_')).Replace('%3A',':').Replace('%2C',',').Replace('%28','(').Replace('%29',')');if($h){$u+='#'+[Uri]::EscapeDataString($h.Replace(' ','_'))}}
    if($u -notmatch '^https://'){Say-Bad "$($s.id): $u"}; $n=$t; if($u -match 'wikipedia\.org'){$n="Wikipedia: $t"}; $s.src+="$n|$u"
  } elseif($k -eq 'proof'){
    $i=$v.IndexOf(' :: '); $a=Get-Article $v.Substring(0,$i); $w=$v.Substring($i+4); if(!$a){Say-Bad "$($s.id): no article $($v.Substring(0,$i))"}elseif($a.text.IndexOf($w,[StringComparison]::OrdinalIgnoreCase) -lt 0){Say-Bad "$($s.id): not in the article: $w"}else{$s.n++}
  } elseif('odds','on','where','tease','desc','found' -contains $k){ if($k -eq 'odds'){$v=($v -replace '\s*\|\s*','|')}; if($null -eq $s){Say-Bad "no secret before: $line"}else{$s[$k]=$v} } else {Say-Bad "what is: $line"}
}
foreach($s in $list){ if(!$s.n){Say-Bad "$($s.id): no proof"}; if(!$s.src.Count){Say-Bad "$($s.id): no source"}; if(!$s.tease -or !$s.desc){Say-Bad "$($s.id): not finished"}; foreach($x in "$($s.on)".Split(',')){ if($x -and $s.g.sys.Split(',') -notcontains $x){Say-Bad "$($s.id): $x isn't a console of the game"} } }
if($bad){"$bad problems, nothing written";exit 1}
$out=New-Object Text.StringBuilder; $since='3.3'
foreach($g in $games){ [void]$out.Append((@('G',$g.key,$g.title,($g.arts -join '|'),($g.names -replace '\s*;\s*','|'),$g.date,$g.dev,$g.pub,$g.langs,$g.sys) -join "`t")+"`n") }
foreach($s in $list){ [void]$out.Append((@('S',$s.id,$s.g.key,$s.cat,$s.name,$s.sure,$s.sp,$s.odds,$s.on,$s.where,$since,$s.tease,$s.desc,$s.found,($s.src -join ' ;; ')) -join "`t")+"`n") }
[IO.File]::WriteAllText("$here\secrets.tsv",$out.ToString(),(New-Object Text.UTF8Encoding($false)))
"$($list.Count) entries for $($games.Count) games"; $list|group {$_.cat}|%{"  $($_.Name) $($_.Count)"}
