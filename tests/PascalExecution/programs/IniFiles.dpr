program IniFiles;
{ System.IniFiles (TO-DO-PAS "Native Pascal: System.IniFiles"; TO-DO-PAS "Native Pascal: System.IniFiles' Spaces and
  True, as dcc64"): TMemIniFile reading a file with every kind of line (comments, lines before the first section, lines
  without =, white space, quotes, a section repeated, sub-sections, an empty section), each type's value and its
  default, and writing it back with UpdateFile; its case sensitivity, its encodings (UTF-16 and UTF-8 with their byte
  order marks, UTF-8 and ANSI without), SetStrings, GetStrings, Rename, Clear and AutoSave; TIniFile changing only the
  lines it writes, reading quoted values as Windows does, and failing to write where it cannot; THashedStringList's
  lookups as the list changes. The output is dcc64 37.0's: TMemIniFile drops comments, the lines before the first
  section and a repeated section's lines, and reads a file without a byte order mark as ANSI; ReadBool takes an
  integer only; the sub-sections are added to the list; TIniFile erases a section's first instance; THashedStringList
  keeps its tables when CaseSensitive changes. The TIniFile's file is not named win.ini, which Windows maps. }
uses
  System.SysUtils, System.Classes, System.IOUtils, System.IniFiles;

var
  Root: string;

function Joined(Strings: TStrings): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to Strings.Count - 1 do
  begin
    if I > 0 then
      Result := Result + '|';
    Result := Result + Strings[I];
  end;
  Result := '[' + Result + ']';
end;

procedure ShowFile(const Path: string);
var
  Lines: TStringList;
  Line: string;
begin
  Lines := TStringList.Create;
  try
    Lines.Text := TFile.ReadAllText(Path);
    for Line in Lines do
      WriteLn('> ', Line, '|');
  finally
    Lines.Free;
  end;
end;

procedure WriteBytes(const Path, Text: string; const Prefix: array of Byte; Ansi: Boolean);
var
  Bytes, Body: TBytes;
  I: Integer;
begin
  if Ansi then
    Body := TEncoding.ANSI.GetBytes(Text)
  else
    Body := TEncoding.UTF8.GetBytes(Text);
  SetLength(Bytes, Length(Prefix) + Length(Body));
  for I := 0 to High(Prefix) do
    Bytes[I] := Prefix[I];
  for I := 0 to High(Body) do
    Bytes[Length(Prefix) + I] := Body[I];
  TFile.WriteAllBytes(Path, Bytes);
end;

function FirstBytes(const Path: string; Count: Integer): string;
var
  Bytes: TBytes;
  I: Integer;
begin
  Bytes := TFile.ReadAllBytes(Path);
  Result := IntToStr(Length(Bytes)) + ':';
  for I := 0 to Count - 1 do
    Result := Result + ' ' + IntToHex(Bytes[I], 2);
end;

procedure MemRead;
const
  Text = '; header comment'#13#10'orphan=before any section'#13#10#13#10'[General]'#13#10'Name = Ann Smith  '#13#10
    + 'Count=0x1F'#13#10'Big=9007199254740993'#13#10'Ratio= 2.5'#13#10'Flag=true'#13#10'Off=0'#13#10'Bad=abc'#13#10
    + 'Quoted="  spaced  "'#13#10'Date=11/9/2026'#13#10'Time=1:02:03 PM'#13#10'When=11/9/2026 1:02:03 PM'#13#10
    + 'Hex=00FF10ab'#13#10'Hex2=0A1G22'#13#10'# not=a key'#13#10'no equals sign'#13#10'; a comment in a section'#13#10'  [ Spaced ]  '#13#10'key = value'#13#10
    + '[general]'#13#10'Extra=merged'#13#10'Name=second'#13#10'[A\B]'#13#10'x=1'#13#10'[A\B\C]'#13#10'y=2'#13#10
    + '[A\D]'#10'z=3'#13'[Empty]'#13#10;
var
  Path, Line: string;
  Ini: TMemIniFile;
  S: TStringList;
  M: TMemoryStream;
  Bytes: TBytes;
  I: Integer;
begin
  WriteLn('-- TMemIniFile read');
  Path := TPath.Combine(Root, 'mem.ini');
  WriteBytes(Path, Text, [], False);
  Ini := TMemIniFile.Create(Path);
  S := TStringList.Create;
  M := TMemoryStream.Create;
  try
    WriteLn(Ini.ReadString('General', 'Name', '?'), '|', Ini.ReadString('GENERAL', 'name', '?'), '|', Ini.ReadString('General', 'Missing', 'default'), '|', Ini.ReadString('Nowhere', 'Name', 'none'));
    WriteLn(Ini.ReadInteger('General', 'Count', -1), ' ', Ini.ReadInt64('General', 'Big', -1), ' ', Ini.ReadFloat('General', 'Ratio', -1):0:2, ' ', Ini.ReadBool('General', 'Flag', False), ' ', Ini.ReadBool('General', 'Off', True));
    WriteLn(Ini.ReadInteger('General', 'Bad', -1), ' ', Ini.ReadBool('General', 'Bad', True), ' ', Ini.ReadFloat('General', 'Bad', 0.5):0:2, ' ', Ini.ReadInteger('General', 'Name', 7), ' ', Ini.ReadString('General', 'Quoted', '?'));
    WriteLn(FormatDateTime('yyyy-mm-dd', Ini.ReadDate('General', 'Date', 0)), ' ', FormatDateTime('hh:nn:ss', Ini.ReadTime('General', 'Time', 0)), ' ', FormatDateTime('yyyy-mm-dd hh:nn:ss', Ini.ReadDateTime('General', 'When', 0)), ' ', Ini.ReadDate('General', 'Bad', 1.5):0:1);
    WriteLn(Ini.ReadBinaryStream('General', 'Hex', M), ' ', M.Size, ' ', M.Position, ' ', Ini.ReadBinaryStream('General', 'Missing', M), ' ', Ini.ReadBinaryStream('General', 'Hex2', M), ' ', M.Size);
    SetLength(Bytes, M.Size);
    M.Position := 0;
    M.ReadBuffer(Bytes, Length(Bytes));
    Line := '';
    for I := 0 to High(Bytes) do
      Line := Line + IntToStr(Bytes[I]) + ' ';
    WriteLn(Trim(Line));
    WriteLn(Ini.ReadString('General', 'Extra', '?'), ' ', Ini.ReadString('Spaced', 'key', '?'), ' ', Ini.ReadString('A\B\C', 'y', '?'), ' ', Ini.ReadString('A\D', 'z', '?'));
    Ini.ReadSections(S);
    WriteLn(Joined(S));
    Ini.ReadSection('General', S);
    WriteLn(Joined(S));
    Ini.ReadSectionValues('Spaced', S);
    WriteLn(Joined(S));
    WriteLn(Ini.SectionExists('General'), ' ', Ini.SectionExists('Empty'), ' ', Ini.SectionExists('Nowhere'), ' ', Ini.ValueExists('General', 'COUNT'), ' ', Ini.ValueExists('General', 'no equals sign'), ' ', Ini.ValueExists('Empty', 'x'));
    Ini.ReadSubSections('A', S);
    WriteLn(Joined(S));
    Ini.ReadSubSections('A', S, True);
    WriteLn(Joined(S));
    Ini.ReadSections('A', S);
    WriteLn(Joined(S));
    Ini.ReadSubSections('', S);
    WriteLn(Joined(S));
    WriteLn(Ini.Encoding = TEncoding.UTF8, ' ', Ini.Modified, ' ', Ini.CaseSensitive, ' ', Ini.FileName = Path);
  finally
    M.Free;
    S.Free;
    Ini.Free;
  end;
  Ini := TMemIniFile.Create(Path, nil, True);
  try
    WriteLn(Ini.ReadString('general', 'Extra', '?'), ' ', Ini.ReadString('General', 'Extra', '?'), ' ', Ini.ReadString('General', 'name', '?'), ' ', Ini.ValueExists('General', 'name'), ' ', Ini.CaseSensitive);
    Ini.CaseSensitive := False;
    WriteLn(Ini.ReadString('GENERAL', 'name', '?'), ' ', Ini.ReadString('general', 'extra', '?'));
  finally
    Ini.Free;
  end;
end;

procedure MemWrite;
var
  Path: string;
  Ini: TMemIniFile;
  M: TMemoryStream;
  Bytes: TBytes;
begin
  WriteLn('-- TMemIniFile written');
  Path := TPath.Combine(Root, 'mem.ini');
  Ini := TMemIniFile.Create(Path);
  M := TMemoryStream.Create;
  try
    Ini.WriteString('General', 'Name', 'Bob');
    Ini.WriteInteger('General', 'Count', -42);
    Ini.WriteInt64('Numbers', 'Big', -9007199254740993);
    Ini.WriteBool('Numbers', 'Yes', True);
    Ini.WriteBool('Numbers', 'No', False);
    Ini.WriteFloat('Numbers', 'Ratio', 0.125);
    Ini.WriteDate('Dates', 'Date', EncodeDate(2026, 11, 9));
    Ini.WriteTime('Dates', 'Time', EncodeTime(13, 2, 3, 0));
    Ini.WriteDateTime('Dates', 'When', EncodeDate(2026, 11, 9) + EncodeTime(13, 2, 3, 0));
    SetLength(Bytes, 4);
    Bytes[0] := 1;
    Bytes[1] := $10;
    Bytes[2] := 254;
    Bytes[3] := $5A;
    M.WriteBuffer(Bytes, 4);
    M.Position := 1;
    Ini.WriteBinaryStream('Numbers', 'Bytes', M);
    Ini.DeleteKey('General', 'Bad');
    Ini.DeleteKey('General', 'Nothing');
    Ini.EraseSection('Spaced');
    Ini.EraseSection('A\B\C');
    Ini.EraseSection('Nowhere');
    Write(Ini.Modified, ' ');
    Ini.UpdateFile;
    WriteLn(Ini.Modified, ' ', M.Position);
  finally
    M.Free;
    Ini.Free;
  end;
  ShowFile(Path);
  Ini := TMemIniFile.Create(Path);
  try
    WriteLn(Ini.ReadInt64('Numbers', 'Big', 0), ' ', Ini.ReadBool('Numbers', 'Yes', False), ' ', Ini.ReadBool('Numbers', 'No', True), ' ', Ini.ReadFloat('Numbers', 'Ratio', 0):0:3, ' ', FormatDateTime('yyyy-mm-dd hh:nn:ss', Ini.ReadDateTime('Dates', 'When', 0)), ' ', Ini.ReadString('Numbers', 'Bytes', '?'));
  finally
    Ini.Free;
  end;
end;

procedure Encodings;
var
  Path, S: string;
  Ini: TMemIniFile;
begin
  WriteLn('-- encodings');
  Path := TPath.Combine(Root, 'utf16.ini');
  Ini := TMemIniFile.Create(Path, TEncoding.Unicode);
  try
    Ini.WriteString('S', 'Text', 'caf' + #$E9 + ' ' + #$20AC);
    Ini.UpdateFile;
  finally
    Ini.Free;
  end;
  WriteLn(FirstBytes(Path, 4));
  Ini := TMemIniFile.Create(Path);
  try
    S := Ini.ReadString('S', 'Text', '');
    WriteLn(Ini.Encoding = TEncoding.Unicode, ' ', Length(S), ' ', Ord(S[4]), ' ', Ord(S[6]));
    Ini.WriteString('S', 'More', 'x');
    Ini.UpdateFile;
  finally
    Ini.Free;
  end;
  WriteLn(FirstBytes(Path, 4));
  Path := TPath.Combine(Root, 'bom.ini');
  WriteBytes(Path, '[S]'#13#10'k=' + #$E9, [$EF, $BB, $BF], False);
  Ini := TMemIniFile.Create(Path);
  try
    WriteLn(Ini.Encoding = TEncoding.UTF8, ' ', Ord(Ini.ReadString('S', 'k', '?')[1]));
    Ini.UpdateFile;
  finally
    Ini.Free;
  end;
  WriteLn(FirstBytes(Path, 4));
  Path := TPath.Combine(Root, 'ansi.ini');
  WriteBytes(Path, '[S]'#13#10'k=' + #$E9 + 'AB'#13#10, [], True);
  Ini := TMemIniFile.Create(Path);
  try
    S := Ini.ReadString('S', 'k', '?');
    WriteLn(Ini.Encoding = TEncoding.ANSI, ' ', Length(S), ' ', Ord(S[1]), ' ', Copy(S, 2, 2));
    Ini.UpdateFile;
  finally
    Ini.Free;
  end;
  WriteLn(FirstBytes(Path, 1));
  Path := TPath.Combine(Root, 'utf8.ini');
  WriteBytes(Path, '[S]'#13#10'k=' + #$E9 + #$20AC, [], False);
  Ini := TMemIniFile.Create(Path);
  try
    S := Ini.ReadString('S', 'k', '?');
    WriteLn(Ini.Encoding = TEncoding.UTF8, ' ', Length(S), ' ', Ord(S[1]), ' ', Ord(S[2]));
    Ini.UpdateFile;
  finally
    Ini.Free;
  end;
  WriteLn(FirstBytes(Path, 1));
  Path := TPath.Combine(Root, 'new.ini');
  Ini := TMemIniFile.Create(Path);
  try
    WriteLn(Ini.Encoding = nil);
    Ini.WriteString('S', 'k', #$E9);
    Ini.UpdateFile;
  finally
    Ini.Free;
  end;
  WriteLn(FirstBytes(Path, 1));
end;

procedure SetAndGetStrings;
var
  L: TStringList;
  Ini: TMemIniFile;
begin
  WriteLn('-- SetStrings, GetStrings, Rename, Clear, AutoSave');
  L := TStringList.Create;
  Ini := TMemIniFile.Create(TPath.Combine(Root, 'none.ini'));
  try
    L.Text := '[One]'#13#10'a = 1'#13#10'; note'#13#10'[Two]'#13#10'b=2';
    Ini.SetStrings(L);
    L.Clear;
    L.Add('kept');
    Ini.GetStrings(L);
    WriteLn(Joined(L));
    Ini.Rename(TPath.Combine(Root, 'renamed.ini'), False);
    Ini.UpdateFile;
    WriteLn(TFile.Exists(TPath.Combine(Root, 'none.ini')), ' ', TFile.Exists(TPath.Combine(Root, 'renamed.ini')), ' ', Ini.ReadString('One', 'a', '?'));
    Ini.Clear;
    WriteLn(Ini.Modified, ' ', Ini.SectionExists('One'), ' ', Ini.ReadString('One', 'a', 'cleared'));
    Ini.Rename(TPath.Combine(Root, 'renamed.ini'), True);
    WriteLn(Ini.ReadString('One', 'a', '?'), ' ', Ini.Modified);
    Ini.WriteString('Two', 'c', '3');
    Ini.AutoSave := True;
  finally
    Ini.Free;
    L.Free;
  end;
  ShowFile(TPath.Combine(Root, 'renamed.ini'));
end;

procedure WindowsStyle;
const
  Text = '; settings'#13#10'[Main]'#13#10'  Color = red   '#13#10'Quoted = "a b"'#13#10'Single='' c '''#13#10'Size=10'#13#10
    + #13#10'[Other]'#13#10'a=1'#13#10'[main]'#13#10'Later=x'#13#10;
var
  Path: string;
  Ini: TIniFile;
  S: TStringList;
begin
  WriteLn('-- TIniFile');
  Path := TPath.Combine(Root, 'profile.ini');
  WriteBytes(Path, Text, [], False);
  Ini := TIniFile.Create(Path);
  S := TStringList.Create;
  try
    WriteLn(Ini.ReadString('Main', 'Color', '?'), '|', Ini.ReadString('MAIN', 'quoted', '?'), '|', Ini.ReadString('Main', 'Single', '?'), '|', Ini.ReadString('Main', 'Later', 'first section only'), '|', Ini.ReadInteger('Main', 'Size', 0));
    Ini.WriteInteger('Main', 'Size', 20);
    Ini.WriteString('Main', 'New', 'added');
    Ini.WriteString('Third', 'k', 'v');
    Ini.DeleteKey('Other', 'a');
    Ini.DeleteKey('Other', 'none');
    ShowFile(Path);
    Ini.ReadSections(S);
    WriteLn(Joined(S));
    Ini.ReadSection('Main', S);
    WriteLn(Joined(S));
    Ini.ReadSectionValues('Main', S);
    WriteLn(Joined(S));
    WriteLn(Ini.SectionExists('Other'), ' ', Ini.SectionExists('Third'), ' ', Ini.ValueExists('Main', 'new'), ' ', Ini.ValueExists('Main', 'Later'));
    Ini.EraseSection('Main');
    Ini.EraseSection('Other');
    Ini.UpdateFile;
    ShowFile(Path);
  finally
    S.Free;
    Ini.Free;
  end;
  Ini := TIniFile.Create(TPath.Combine(Root, 'fresh.ini'));
  try
    WriteLn(Ini.ReadString('S', 'k', 'absent'), ' ', TFile.Exists(Ini.FileName));
    Ini.WriteBool('S', 'k', True);
    WriteLn(Ini.ReadBool('S', 'k', False), ' ', TFile.ReadAllText(Ini.FileName) = '[S]'#13#10'k=1'#13#10);
  finally
    Ini.Free;
  end;
  Ini := TIniFile.Create(TPath.Combine(Root, 'missing\folder\x.ini'));
  try
    try
      Ini.WriteString('S', 'k', 'v');
      WriteLn('written');
    except
      on E: EIniFileException do
        WriteLn(E.ClassName, ': ', E.Message = 'Unable to write to ' + Ini.FileName);
    end;
  finally
    Ini.Free;
  end;
end;

procedure Hashed;
var
  L: THashedStringList;
begin
  WriteLn('-- THashedStringList');
  L := THashedStringList.Create;
  try
    L.Add('alpha=1');
    L.Add('Beta=2');
    L.Add('gamma');
    L.Add('ALPHA=3');
    WriteLn(L.IndexOf('GAMMA'), ' ', L.IndexOfName('alpha'), ' ', L.IndexOfName('beta'), ' ', L.IndexOfName('gamma'), ' ', L.Values['Beta'], ' ', L.IndexOf('delta'));
    L.Delete(0);
    WriteLn(L.IndexOfName('alpha'), ' ', L.IndexOf('gamma'), ' ', L.Values['ALPHA']);
    L.Insert(0, 'delta=4');
    L.Exchange(1, 2);
    WriteLn(L.IndexOfName('delta'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('beta'));
    L[3] := 'omega=9';
    WriteLn(L.IndexOfName('alpha'), ' ', L.IndexOfName('omega'), ' ', L.IndexOf('GAMMA'));
    L.CaseSensitive := True;
    WriteLn(L.IndexOf('GAMMA'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('Beta'), ' ', L.IndexOfName('beta'));
    L.NameValueSeparator := ':';
    Write(L.IndexOfName('delta'), ' ');
    L.Add('key:value');
    WriteLn(L.IndexOfName('key'), ' ', L.IndexOfName('delta'), ' ', L.Values['key']);
    L.Sorted := True;
    WriteLn(L.IndexOf('gamma'), ' ', L.IndexOfName('key'), ' ', Joined(L));
    L.Clear;
    WriteLn(L.IndexOf('gamma'), ' ', L.Count);
  finally
    L.Free;
  end;
end;

begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-inifiles-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Root);
  try
    MemRead;
    MemWrite;
    Encodings;
    SetAndGetStrings;
    WindowsStyle;
    Hashed;
  finally
    TDirectory.Delete(Root, True);
  end;
end.

(* Output:
-- TMemIniFile read
Ann Smith|Ann Smith|default|none
31 9007199254740993 2.50 FALSE FALSE
-1 TRUE 0.50 7 "  spaced  "
2026-11-09 13:02:03 2026-11-09 13:02:03 1.5
4 4 0 0 4 4
10 0 0 171
? value 2 3
[General|Spaced|A\B|A\B\C|A\D|Empty]
[Name|Count|Big|Ratio|Flag|Off|Bad|Quoted|Date|Time|When|Hex|Hex2|# not|no equals sign]
[key=value]
TRUE TRUE FALSE TRUE TRUE FALSE
[key=value|B|D]
[key=value|B|D|B|B\C|D]
[key=value|B|D|B|B\C|D|A\B|A\B\C|A\D]
[key=value|B|D|B|B\C|D|A\B|A\B\C|A\D|General|Spaced|Empty]
FALSE FALSE FALSE TRUE
merged ? ? FALSE TRUE
Ann Smith ?
-- TMemIniFile written
TRUE FALSE 4
> [General]|
> Name=Bob|
> Count=-42|
> Big=9007199254740993|
> Ratio=2.5|
> Flag=true|
> Off=0|
> Quoted="  spaced  "|
> Date=11/9/2026|
> Time=1:02:03 PM|
> When=11/9/2026 1:02:03 PM|
> Hex=00FF10ab|
> Hex2=0A1G22|
> # not=a key|
> no equals sign|
> |
> [A\B]|
> x=1|
> |
> [A\D]|
> z=3|
> |
> [Empty]|
> |
> [Numbers]|
> Big=-9007199254740993|
> Yes=1|
> No=0|
> Ratio=0.125|
> Bytes=10FE5A|
> |
> [Dates]|
> Date=11/9/2026|
> Time=1:02:03 PM|
> When=11/9/2026 1:02:03 PM|
> |
-9007199254740993 TRUE FALSE 0.125 2026-11-09 13:02:03 10FE5A
-- encodings
42: FF FE 5B 00
TRUE 6 233 8364
58: FF FE 5B 00
TRUE 233
16: EF BB BF 5B
TRUE 3 233 AB
14: 5B
FALSE 5 195 169
16: 5B
TRUE
12: 5B
-- SetStrings, GetStrings, Rename, Clear, AutoSave
[kept|[One]|a=1||[Two]|b=2|]
FALSE TRUE 1
TRUE FALSE cleared
1 FALSE
> [One]|
> a=1|
> |
> [Two]|
> b=2|
> c=3|
> |
-- TIniFile
red|a b| c |first section only|10
> ; settings|
> [Main]|
>   Color = red   |
> Quoted = "a b"|
> Single=' c '|
> Size=20|
> New=added|
> |
> [Other]|
> [main]|
> Later=x|
> [Third]|
> k=v|
[Main|Other|main|Third]
[Color|Quoted|Single|Size|New]
[Color=red|Quoted=a b|Single= c |Size=20|New=added]
FALSE TRUE TRUE FALSE
> ; settings|
> |
> [main]|
> Later=x|
> [Third]|
> k=v|
absent FALSE
TRUE TRUE
EIniFileException: TRUE
-- THashedStringList
2 0 1 -1 2 -1
2 1 3
0 1 2
-1 3 1
1 -1 -1 -1
-1 4 -1 value
2 3 [Beta=2|delta=4|gamma|key:value|omega=9]
-1 0
*)
