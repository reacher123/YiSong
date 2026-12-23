Add-Type -AssemblyName System.Windows.Forms,System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$form=New-Object Windows.Forms.Form
$form.Font=[Drawing.Font]::new('Microsoft YaHei UI',10)
$form.Text=L "$brand · 模组管理" "$display · Mod Manager"
$form.StartPosition='CenterScreen'
$form.FormBorderStyle='FixedDialog';$form.MaximizeBox=$false
$form.ClientSize=[Drawing.Size]::new(730,398)
$form.BackColor=[Drawing.Color]::White
function Add-Field($type,$value,$x,$y,$w,$h){
 $c=New-Object "Windows.Forms.$type";$c.Text=$value;$c.SetBounds($x,$y,$w,$h)
 $form.Controls.Add($c);return $c
}
$title=Add-Field Label $display 25 20 395 38
$title.Font=[Drawing.Font]::new('Microsoft YaHei UI',17,[Drawing.FontStyle]::Bold)
$versionLabel=Add-Field Label "本机安装包   $release" 475 25 225 28
$versionLabel.TextAlign='MiddleRight'
$status=Add-Field Label '' 27 68 668 48
$status.ForeColor=[Drawing.Color]::FromArgb(25,103,91)
[void](Add-Field Label '丝之歌' 27 128 76 28)
$box=Add-Field TextBox "$Silk" 105 125 498 30
$b1=Add-Field Button '浏览…' 616 122 84 32
[void](Add-Field Label '九日' 27 174 76 28)
$src=Add-Field TextBox "$Nine" 105 171 498 30
$b2=Add-Field Button '浏览…' 616 168 84 32
function Browse-Exe($field,$name){
 $dialog=New-Object Windows.Forms.OpenFileDialog
 $dialog.Filter="$name|$name"
 try{if($dialog.ShowDialog($form) -eq 'OK'){$field.Text=$dialog.FileName}}finally{$dialog.Dispose()}
}
$b1.Add_Click({Browse-Exe $box $game})
$b2.Add_Click({Browse-Exe $src $donor})
$notice=Add-Field Label '' 27 219 675 49
$notice.ForeColor=[Drawing.Color]::DimGray
$busy=Add-Field Label '' 27 276 675 35
$busy.ForeColor=[Drawing.Color]::SaddleBrown
$scan=Add-Field Button '重新扫描' 28 328 125 42
$uninstall=Add-Field Button '卸载…' 167 328 112 42
$uninstall.ForeColor=[Drawing.Color]::Maroon
$install=Add-Field Button '一键安装' 404 328 140 42
$update=Add-Field Button '一键更新' 558 328 140 42
$timer=New-Object Windows.Forms.Timer
$timer.Interval=1500
if($English){
 $versionLabel.Text="Installer   $release"
 $form.Controls|ForEach-Object {$control=$_;switch($control.Text){'丝之歌'{$control.Text='Silksong'} '九日'{$control.Text='Nine Sols'} '浏览…'{$control.Text='Browse…'}}}
 $scan.Text='Rescan';$uninstall.Text='Uninstall…';$install.Text='Install';$update.Text='Update'
}
function Sync-Buttons{
 $running=[bool](Get-Process 'Hollow Knight Silksong' -ErrorAction SilentlyContinue)
 $busy.Text=if($running){'游戏运行中，仅供查看。正常退出游戏后将自动恢复操作。'}else{''}
 if($English -and $running){$busy.Text='Close the game to make changes.'}
 $mode=$status.Tag
 $install.Enabled=!$running -and $mode -eq 'Install' -and $src.Text.Length -gt 0
 $update.Enabled=!$running -and $mode -eq 'Update'
 $uninstall.Enabled=!$running -and $mode -in 'Update','Current'
}
function Refresh-Setup{
 $status.Tag='Error'
 try{
  $info=Invoke-Setup Scan $box.Text $src.Text
  $status.Text=$info.Text;$status.Tag=$info.Mode
 }catch{$status.Text=$_.Exception.Message}
 $src.Enabled=$b2.Enabled=$true
 $notice.Text=switch($status.Tag){
  'Install' {'安装时补齐缺少的前置和中文 ModMenu。启动 Steam 后共用游戏存档，首次安装将从本机九日生成缓存，可能需要数分钟。'}
  'Update' {'更新前自动备份旧插件和清单。保留改键、存档、显示设置及其他模组。'}
  'Current' {'通过 Steam 启动游戏。卸载按本机安装清单执行，保留存档和原有模组。'}
  default {'请核对游戏路径和本机安装清单。'}
 }
 if($English){$notice.Text=switch($status.Tag){
 'Install' {'Select both games. First setup prepares local data and may take several minutes. Includes ModMenu without the Chinese translation.'}
 'Current' {'Launch from Steam. Your existing saves and mods are shared.'}
 'Update' {'Update the plugin or change the Nine Sols folder. Settings are backed up first.'}
 default {'Check game paths and the installation record.'}}}
 Sync-Buttons
}
function Start-Operation($op){
 $timer.Stop()
 try{
  Refresh-Setup
  $button=@{Install=$install;Update=$update;Remove=$uninstall}[$op]
  if(!$button.Enabled){return}
  if($op -eq 'Remove'){
   $question="确认从以下位置卸载 $brand？"+[Environment]::NewLine+$box.Text+[Environment]::NewLine+'同时移除安装时新增且未改动的前置。若其他模组也需要这些前置，请先取消。存档保留，改过的羿之歌配置会备份。'
   if($English){$question="Uninstall $display from $($box.Text)? Unmodified dependencies added by setup will also be removed. Cancel if other mods need them. Saves are retained."}
   if([Windows.Forms.MessageBox]::Show($form,$question,$display,'YesNo','Warning','Button2') -ne 'Yes'){return}
  }
  $form.Enabled=$false;$busy.Text='正在准备本机资源，首次安装需数分钟，请稍候…';if($English){$busy.Text='Preparing local files. First setup may take several minutes.'};$form.Refresh()
  $message=Invoke-Setup $op $box.Text $src.Text|Out-String
  $form.Enabled=$true
  [void][Windows.Forms.MessageBox]::Show($form,$message,$display)
 }catch{$form.Enabled=$true;[void][Windows.Forms.MessageBox]::Show($form,$_.Exception.Message,$display)}
 finally{$form.Enabled=$true;Refresh-Setup;$timer.Start()}
}
$scan.Add_Click({
 if(!$box.Text -or !(Test-Path -LiteralPath $box.Text)){$box.Text=Find-GameExe $game}
 if(!$src.Text -or !(Test-Path -LiteralPath $src.Text)){$src.Text=Find-GameExe $donor}
 Refresh-Setup
})
$box.Add_TextChanged({Refresh-Setup})
$src.Add_TextChanged({Refresh-Setup})
$install.Add_Click({Start-Operation Install})
$update.Add_Click({Start-Operation Update})
$uninstall.Add_Click({Start-Operation Remove})
$timer.Add_Tick({Sync-Buttons})
Refresh-Setup
$timer.Start()
if($env:NW_FORM_TEST -eq '1'){$form.Add_Shown({$form.Close()})}
try{[void]$form.ShowDialog()}finally{$timer.Dispose();$form.Dispose()}
