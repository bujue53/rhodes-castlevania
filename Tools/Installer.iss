; Built with official Inno Setup. The compiler is kept outside the repository.
#define ProjectRoot AddBackslash(SourcePath) + ".."
#define AppVersion "0.7.0"
[Setup]
AppId={{7A8B6C1E-727A-48A0-B107-034A076594D0}
AppName=终末回廊
AppVersion={#AppVersion}
AppVerName=终末回廊 {#AppVersion} 工业行动
AppPublisher=bujue53
AppPublisherURL=https://github.com/bujue53/rhodes-castlevania
AppSupportURL=https://github.com/bujue53/rhodes-castlevania/issues
DefaultDirName={localappdata}\Programs\RhodesCastlevania
DefaultGroupName=终末回廊
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#ProjectRoot}\Deliverables
OutputBaseFilename=RhodesCastlevania-{#AppVersion}-Windows-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\RhodesCastlevania.exe
VersionInfoVersion={#AppVersion}
DisableProgramGroupPage=yes
SetupLogging=yes
[Languages]
Name: "chinesesimp"; MessagesFile: "ChineseSimplified.isl"
[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; Flags: unchecked
[Files]
Source: "{#ProjectRoot}\Builds\Windows\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\终末回廊"; Filename: "{app}\RhodesCastlevania.exe"
Name: "{group}\游玩说明"; Filename: "{app}\PLAYING.txt"
Name: "{autodesktop}\终末回廊"; Filename: "{app}\RhodesCastlevania.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\RhodesCastlevania.exe"; Description: "开始游玩终末回廊"; Flags: nowait postinstall skipifsilent
