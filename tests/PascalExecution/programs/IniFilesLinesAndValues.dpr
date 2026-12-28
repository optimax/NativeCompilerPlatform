program IniFilesLinesAndValues;
{ System.IniFiles as dcc64 37.0's (TO-DO-PAS "Native Pascal: System.IniFiles' Spaces and True, as dcc64"): TMemIniFile's
  lines (comments, lines before the first section, lines without =, a section repeated, names found as written, a name
  with = in it), its lists (cleared or added to), its sub-sections and its encodings; the text TCustomIniFile reads as an
  integer, a Boolean, a real and a date, and ReadBinaryStream's bytes and count; TIniFile through Windows' profile
  functions (quotes, white space, comments, a section's first instance, the lines a change leaves, its errors); and
  THashedStringList's tables kept when CaseSensitive or NameValueSeparator change. The output is dcc64's. }
uses
  System.SysUtils, System.Classes, System.IOUtils, System.IniFiles;

type
  TFixed = class(TCustomIniFile)
  public
    Value: string;
    function ReadString(const Section, Ident, Default: string): string; override;
    procedure WriteString(const Section, Ident, Value: string); override;
    procedure ReadSection(const Section: string; Strings: TStrings); override;
    procedure ReadSections(Strings: TStrings); override;
    procedure ReadSectionValues(const Section: string; Strings: TStrings); override;
    procedure EraseSection(const Section: string); override;
    procedure DeleteKey(const Section, Ident: string); override;
    procedure UpdateFile; override;
  end;

var
  Root: string;

function TFixed.ReadString(const Section, Ident, Default: string): string;
begin
  if Ident = 'missing' then
    Result := Default
  else
    Result := Value;
end;

procedure TFixed.WriteString(const Section, Ident, Value: string);
begin
  WriteLn('  written [', Value, ']');
end;

procedure TFixed.ReadSection(const Section: string; Strings: TStrings);
begin
end;

procedure TFixed.ReadSections(Strings: TStrings);
begin
  Strings.Clear;
  Strings.Add('One');
  Strings.Add('one\Two');
  Strings.Add('One\Two\Three');
end;

procedure TFixed.ReadSectionValues(const Section: string; Strings: TStrings);
begin
end;

procedure TFixed.EraseSection(const Section: string);
begin
end;

procedure TFixed.DeleteKey(const Section, Ident: string);
begin
end;

procedure TFixed.UpdateFile;
begin
end;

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

procedure Show(Ini: TMemIniFile);
var
  L: TStringList;
begin
  L := TStringList.Create;
  try
    Ini.GetStrings(L);
    WriteLn(Joined(L));
  finally
    L.Free;
  end;
end;

function FileText(const Path: string): string;
begin
  Result := TFile.ReadAllText(Path).Replace(#13#10, '/').Replace(#13, '<CR>').Replace(#10, '<LF>');
end;

function Hex(const Path: string): string;
var
  Bytes: TBytes;
  I: Integer;
begin
  if not TFile.Exists(Path) then
    Exit('(none)');
  Bytes := TFile.ReadAllBytes(Path);
  Result := IntToStr(Length(Bytes)) + ':';
  for I := 0 to High(Bytes) do
    Result := Result + ' ' + IntToHex(Bytes[I], 2);
end;

function Codes(const S: string): string;
var
  C: Char;
begin
  Result := IntToStr(Length(S)) + ':';
  for C in S do
    Result := Result + ' ' + IntToStr(Ord(C));
end;

function Bytes(const A: array of Byte): TBytes;
var
  I: Integer;
begin
  SetLength(Result, Length(A));
  for I := 0 to High(A) do
    Result[I] := A[I];
end;

procedure Attempt(const Title: string; Proc: TProc);
begin
  try
    Proc;
    WriteLn(Title, ': done');
  except
    on E: Exception do
      WriteLn(Title, ': ', E.ClassName, ' ', E.Message.Replace(Root, '<root>'));
  end;
end;

procedure MemLines;
const
  Text = 'top=1'#13#10'; c0'#13#10'[A]'#13#10'k=1'#13#10'  ; c1'#13#10'# h=2'#13#10'bare'#13#10' sp = x y '#13#10
    + '=noname'#13#10'dup=1'#13#10'dup=2'#13#10#13#10'[B]'#13#10'b=1'#13#10'[a]'#13#10'k=again'#13#10'n=new'#13#10
    + '[B]'#13#10'b2=2'#13#10'[ C ]'#13#10'[D'#13#10'd=1'#13#10'x]'#13#10'[]'#13#10'e=1'#13#10'[E] tail'#13#10'f=1'#13#10
    + #9'[T'#9']'#9#13#10#9'k'#9'='#9'v'#9#13#10'a = b = c'#13#10'x=  '#13#10#9';t'#13#10;
var
  Path: string;
  Ini: TMemIniFile;
  S: TStringList;
begin
  WriteLn('-- TMemIniFile lines');
  Path := TPath.Combine(Root, 'lines.ini');
  TFile.WriteAllText(Path, Text);
  Ini := TMemIniFile.Create(Path);
  S := TStringList.Create;
  try
    Show(Ini);
    Ini.ReadSections(S);
    WriteLn('sections ', Joined(S));
    Ini.ReadSection('A', S);
    WriteLn('A keys ', Joined(S));
    Ini.ReadSectionValues('A', S);
    WriteLn('A values ', Joined(S));
    WriteLn(Ini.ReadString('A', 'k', '?'), ' ', Ini.ReadString('A', 'n', '?'), ' ', Ini.ReadString('A', 'bare', '?'), ' ', Ini.ReadString('A', '# h', '?'), ' ', Ini.ReadString('A', 'sp', '?'), '|', Ini.ReadString('A', '', '?'), ' ', Ini.ReadString('A', 'dup', '?'), ' ', Ini.ReadString('B', 'b2', '?'), ' ', Ini.ReadString('A', '; c1', '?'), ' ', Ini.ReadString('T', 'k', '?'), ' ', Ini.ReadString('T', 'a', '?'), '|', Ini.ReadString('T', 'x', '?'), '|');
    WriteLn(Ini.ValueExists('A', 'bare'), ' ', Ini.ValueExists('A', 'k'), ' ', Ini.ValueExists('A', 'n'), ' ', Ini.ValueExists('A', '; c1'), ' ', Ini.ValueExists('A', ''));
    WriteLn(Ini.SectionExists('C'), ' ', Ini.SectionExists('B'), ' ', Ini.SectionExists('a'), ' ', Ini.SectionExists(''), ' ', Ini.SectionExists('D'), ' ', Ini.SectionExists('x'), ' ', Ini.SectionExists('E'));
    WriteLn(Ini.ReadString('', 'e', '?'), ' ', Ini.ReadString('D', 'd', '?'), ' ', Ini.ReadString('C', 'd', '?'), ' ', Ini.ReadString('E', 'f', '?'), ' ', Ini.ReadString('', 'f', '?'));
    Ini.WriteString('A', ' sp ', ' padded ');
    Ini.WriteString('A', 'new', ' v ');
    Ini.WriteString('A', ' lead', 'w');
    Ini.WriteString('Z', 'z', '');
    Ini.WriteString('A', 'bare', 'now');
    Ini.WriteString('A', 'dup', '3');
    WriteLn(Ini.ReadString('A', 'sp', '?'), '|', Ini.ReadString('A', ' sp ', '?'), '|', Ini.ReadString('A', 'new', '?'), '|', Ini.ReadString('A', 'lead', '?'), '|', Ini.ReadString('A', ' lead', '?'), '|', Ini.ReadString('Z', 'z', '?'), '|');
    WriteLn(Ini.ReadInteger('A', 'new', -1), ' ', Ini.ReadBool('A', 'new', False), ' ', Ini.ReadFloat('A', 'new', -1):0:1);
    Show(Ini);
    Ini.WriteString('A', 'k', 'changed');
    Ini.DeleteKey('A', 'bare');
    Ini.DeleteKey('A', 'dup');
    Show(Ini);
    Ini.UpdateFile;
    WriteLn(FileText(Path));
  finally
    S.Free;
    Ini.Free;
  end;
end;

procedure MemNames;
var
  Ini: TMemIniFile;
  L: TStringList;
begin
  WriteLn('-- TMemIniFile names');
  Ini := TMemIniFile.Create('');
  L := TStringList.Create;
  try
    L.Text := '[S]'#13#10'k=v'#13#10'bare'#13#10'bare=1'#13#10'two'#13#10'two';
    Ini.SetStrings(L);
    WriteLn(Ini.ReadString('S', 'bare', '?'), ' ', Ini.ReadString('S', 'two', '?'), ' ', Ini.ReadString('S', 'BARE', '?'));
    Ini.WriteString('S', 'two', 'x');
    Ini.WriteString('S', 'k=1', 'v');
    Show(Ini);
    WriteLn(Ini.ReadString('S', 'k=1', '?'), ' ', Ini.ReadString('S', 'k', '?'));
    Ini.WriteString('S', 'k=1', 'w');
    Show(Ini);
    WriteLn(Ini.ReadString('S', 'k=1', '?'), ' ', Ini.ReadString('S', 'k', '?'));
    Ini.WriteString('S', 'a=b', 'c');
    Ini.WriteString('S', 'a', 'd');
    Ini.ReadSection('S', L);
    WriteLn(Joined(L), ' ', Ini.ReadString('S', 'a', '?'));
    Ini.DeleteKey('S', 'k=1');
    Ini.DeleteKey('S', 'two');
    Ini.DeleteKey('S', 'bare');
    Ini.ReadSectionValues('S', L);
    WriteLn(Joined(L));
    Ini.WriteString('S', 'z=', 'e');
    Ini.WriteString('S', 'z=', 'f');
    Show(Ini);
  finally
    L.Free;
    Ini.Free;
  end;
end;

procedure MemLists;
var
  Ini: TMemIniFile;
  S, L: TStringList;
begin
  WriteLn('-- TMemIniFile lists');
  Ini := TMemIniFile.Create('');
  S := TStringList.Create;
  L := TStringList.Create;
  try
    L.Text := '[A]'#13#10'k=1'#13#10'[A\B]'#13#10'[A\X\Y]'#13#10'[a\c]'#13#10'[AB]'#13#10'[A\]'#13#10'[\Z]'#13#10'[A\\Q]'#13#10'[Cap]'#13#10'k=1';
    Ini.SetStrings(L);
    S.Add('keep');
    Ini.ReadSections(S);
    WriteLn('ReadSections ', Joined(S));
    S.Clear;
    S.Add('keep');
    Ini.ReadSection('None', S);
    WriteLn('ReadSection none ', Joined(S));
    S.Add('keep');
    Ini.ReadSectionValues('None', S);
    WriteLn('ReadSectionValues none ', Joined(S));
    S.Add('keep');
    Ini.ReadSections('A', S);
    WriteLn('ReadSections A ', Joined(S));
    S.Clear;
    Ini.ReadSections('', S);
    WriteLn('ReadSections empty ', Joined(S));
    S.Clear;
    Ini.ReadSections('A\X', S);
    WriteLn('ReadSections A\X ', Joined(S));
    S.Clear;
    S.Add('keep');
    Ini.ReadSubSections('A', S);
    WriteLn('ReadSubSections A ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('a', S, True);
    WriteLn('ReadSubSections a recursive ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('', S);
    WriteLn('ReadSubSections empty ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('', S, True);
    WriteLn('ReadSubSections empty recursive ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('A\X', S);
    WriteLn('ReadSubSections A\X ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('Cap', S);
    WriteLn('ReadSubSections Cap ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('A\', S);
    WriteLn('ReadSubSections A\ ', Joined(S));
    S.Clear;
    S.Sorted := True;
    S.Duplicates := dupError;
    S.Add('B');
    try
      Ini.ReadSubSections('A', S);
      WriteLn('sorted ', Joined(S));
    except
      on E: Exception do
        WriteLn(E.ClassName, ' ', E.Message);
    end;
    S.Sorted := False;
    WriteLn(Ini.SectionExists('A\X'), ' ', Ini.SectionExists('A\X\Y'), ' ', Ini.SectionExists('AB'));
    Ini.EraseSection('a');
    Ini.WriteString('New', 'n', '1');
    Ini.CaseSensitive := True;
    WriteLn(Ini.ReadString('cap', 'k', '?'), ' ', Ini.ReadString('Cap', 'K', '?'), ' ', Ini.ReadString('Cap', 'k', '?'));
    S.Clear;
    Ini.ReadSections('a', S);
    WriteLn('case-sensitive ReadSections a ', Joined(S));
    Ini.WriteString('cap', 'k', '2');
    Ini.WriteString('Cap', 'K', '3');
    Ini.CaseSensitive := False;
    Show(Ini);
    WriteLn(Ini.ReadString('CAP', 'k', '?'), ' ', Ini.ReadString('cap', 'K', '?'));
    Ini.Modified := False;
    Ini.ReadString('A', 'x', '');
    Write(Ini.Modified, ' ');
    Ini.EraseSection('Nope');
    Write(Ini.Modified, ' ');
    Ini.DeleteKey('Cap', 'nope');
    Write(Ini.Modified, ' ');
    Ini.DeleteKey('Cap', 'k');
    WriteLn(Ini.Modified);
  finally
    L.Free;
    S.Free;
    Ini.Free;
  end;
end;

procedure MemEncoding(const Title: string; Exists: Boolean; const Content: TBytes; Given: TEncoding; UseGiven: Boolean);
var
  Path: string;
  Ini: TMemIniFile;
  Name: string;
begin
  Path := TPath.Combine(Root, 'encoding.ini');
  if Exists then
    TFile.WriteAllBytes(Path, Content)
  else if TFile.Exists(Path) then
    TFile.Delete(Path);
  if UseGiven then
    Ini := TMemIniFile.Create(Path, Given)
  else
    Ini := TMemIniFile.Create(Path);
  try
    if Ini.Encoding = nil then
      Name := 'nil'
    else if Ini.Encoding = TEncoding.ANSI then
      Name := 'ANSI'
    else if Ini.Encoding = TEncoding.UTF8 then
      Name := 'UTF8'
    else if Ini.Encoding = TEncoding.Unicode then
      Name := 'Unicode'
    else if Ini.Encoding = TEncoding.BigEndianUnicode then
      Name := 'BigEndianUnicode'
    else
      Name := 'another';
    Write(Title, ': ', Name, ' ', Codes(Ini.ReadString('S', 'k', '?')));
    Ini.UpdateFile;
    WriteLn(' -> ', Hex(Path));
    Ini.WriteString('S', 'k', 'e' + #$E9);
    Ini.UpdateFile;
    WriteLn('  written -> ', Hex(Path));
  finally
    Ini.Free;
  end;
end;

procedure MemEncodings;
var
  Ini: TMemIniFile;
  Path: string;
begin
  WriteLn('-- TMemIniFile encodings');
  MemEncoding('UTF-8 without a mark', True, Bytes([$5B, $53, $5D, $0D, $0A, $6B, $3D, $C3, $A9, $E2, $82, $AC]), nil, False);
  MemEncoding('UTF-8 with its mark', True, Bytes([$EF, $BB, $BF, $5B, $53, $5D, $0D, $0A, $6B, $3D, $41]), nil, False);
  MemEncoding('ANSI', True, Bytes([$5B, $53, $5D, $0D, $0A, $6B, $3D, $E9]), nil, False);
  MemEncoding('big-endian UTF-16', True, Bytes([$FE, $FF, 0, $5B, 0, $53, 0, $5D, 0, $0A, 0, $6B, 0, $3D, 0, $41]), nil, False);
  MemEncoding('empty', True, nil, nil, False);
  MemEncoding('new', False, nil, nil, False);
  MemEncoding('new, UTF-8 given', False, nil, TEncoding.UTF8, True);
  MemEncoding('new, ANSI given', False, nil, TEncoding.ANSI, True);
  MemEncoding('UTF-8 without a mark, UTF-8 given', True, Bytes([$5B, $53, $5D, $0D, $0A, $6B, $3D, $C3, $A9, $E2, $82, $AC]), TEncoding.UTF8, True);
  MemEncoding('UTF-8 with its mark, ANSI given', True, Bytes([$EF, $BB, $BF, $5B, $53, $5D, $0D, $0A, $6B, $3D, $41]), TEncoding.ANSI, True);
  Path := TPath.Combine(Root, 'set.ini');
  Ini := TMemIniFile.Create(Path);
  try
    Ini.WriteString('S', 'k', #$E9);
    Ini.Encoding := TEncoding.UTF8;
    Ini.UpdateFile;
    WriteLn('UTF-8 set -> ', Hex(Path));
    Ini.Encoding := nil;
    Ini.UpdateFile;
    WriteLn('nil set -> ', Hex(Path));
    Ini.Encoding := TEncoding.Unicode;
    Ini.UpdateFile;
    WriteLn('UTF-16 set -> ', Hex(Path));
    Ini.WriteString('S', 'k', #$20AC + #$0101);
    Ini.Encoding := nil;
    Ini.UpdateFile;
    WriteLn('ANSI''s best fit -> ', Hex(Path));
  finally
    Ini.Free;
  end;
  Ini := TMemIniFile.Create(TPath.Combine(Root, 'no\such.ini'));
  try
    Ini.WriteString('S', 'k', 'v');
    Attempt('UpdateFile', procedure begin Ini.UpdateFile; end);
    Ini.Modified := False;
  finally
    Ini.Free;
  end;
end;

procedure Values;
const
  Texts: array[0..27] of string = ('1', ' 1', '1 ', ' 1 ', '0', ' 0', '2', '-1', 'true', 'True', 'TRUE', 'false', 'False',
    'yes', 'no', '', '0x10', '0X10', '$10', ' $10', 'x10', '1e3', '2.5', ' 2.5 ', '9999999999', #9'1', '+1', '0x');
var
  F: TFixed;
  T: string;
  D: TDateTime;
  S: TStringList;
begin
  WriteLn('-- values read');
  F := TFixed.Create('fixed.ini');
  S := TStringList.Create;
  try
    for T in Texts do
    begin
      F.Value := T;
      WriteLn('[', T.Replace(#9, '<TAB>'), '] integer ', F.ReadInteger('s', 'k', -7), ' Int64 ', F.ReadInt64('s', 'k', -7), ' Boolean ', F.ReadBool('s', 'k', True), ' ', F.ReadBool('s', 'k', False), ' real ', F.ReadFloat('s', 'k', -7):0:3);
    end;
    WriteLn(F.ReadInteger('s', 'missing', 5), ' ', F.ReadBool('s', 'missing', True), ' ', F.ReadFloat('s', 'missing', 1.5):0:1);
    for T in ['11/9/2026', ' 11/9/2026 ', 'bad', '', '1:02:03 PM', ' 1:02:03 PM', '11/9/2026 1:02:03 PM'] do
    begin
      F.Value := T;
      D := F.ReadDate('s', 'k', 1.5);
      Write('[', T, '] date ', D:0:4);
      D := F.ReadTime('s', 'k', 1.5);
      Write(' time ', D:0:4);
      D := F.ReadDateTime('s', 'k', 1.5);
      WriteLn(' date and time ', D:0:4);
    end;
    F.WriteBool('s', 'k', True);
    F.WriteBool('s', 'k', False);
    F.WriteDateTime('s', 'k', EncodeTime(13, 2, 3, 0));
    F.WriteDate('s', 'k', 0);
    WriteLn(F.SectionExists('s'), ' ', F.ValueExists('s', 'k'));
    S.Add('keep');
    F.ReadSections('one', S);
    WriteLn(Joined(S));
    S.Clear;
    F.ReadSubSections('ONE', S, True);
    WriteLn(Joined(S));
  finally
    S.Free;
    F.Free;
  end;
end;

procedure BinaryOne(Ini: TMemIniFile; const Text: string; Stream: TStream; Pre, Pos: Integer);
var
  R, I: Integer;
  B: Byte;
  Content: TBytes;
  Line: string;
  Start: Int64;
begin
  Stream.Size := 0;
  for I := 1 to Pre do
  begin
    B := $E0 + I;
    Stream.WriteBuffer(B, 1);
  end;
  Stream.Position := Pos;
  Ini.WriteString('S', 'k', Text);
  R := Ini.ReadBinaryStream('S', 'k', Stream);
  Start := Stream.Position;
  SetLength(Content, Stream.Size);
  Stream.Position := 0;
  if Length(Content) > 0 then
    Stream.ReadBuffer(Content, Length(Content));
  Line := '';
  for I := 0 to High(Content) do
    Line := Line + ' ' + IntToHex(Content[I], 2);
  WriteLn('[', Text, '] ', Pre, ' bytes, at ', Pos, ', ', Stream.ClassName, ': ', R, ', at ', Start, ':', Line);
end;

procedure Binary;
var
  Ini: TMemIniFile;
  M: TMemoryStream;
  T: TStringStream;
  F: TFileStream;
  Text, Path: string;
begin
  WriteLn('-- ReadBinaryStream');
  Ini := TMemIniFile.Create('');
  M := TMemoryStream.Create;
  T := TStringStream.Create('');
  Path := TPath.Combine(Root, 'stream.bin');
  F := TFileStream.Create(Path, fmCreate);
  try
    for Text in ['0102', '01020', '0G02', '0102GG', 'ab', ' 0102', '0102 ', '', 'x', '0x01'] do
      BinaryOne(Ini, Text, M, 0, 0);
    BinaryOne(Ini, '0102', M, 4, 4);
    BinaryOne(Ini, '0102', M, 4, 2);
    BinaryOne(Ini, '0102', M, 4, 0);
    BinaryOne(Ini, '010203040506', M, 4, 2);
    BinaryOne(Ini, '01G2', M, 4, 1);
    BinaryOne(Ini, '', M, 4, 1);
    BinaryOne(Ini, '0102', T, 4, 0);
    BinaryOne(Ini, '0102', F, 4, 0);
    BinaryOne(Ini, '01G2', F, 4, 2);
    BinaryOne(Ini, '010203040506', F, 4, 2);
    BinaryOne(Ini, '', F, 4, 2);
  finally
    F.Free;
    T.Free;
    M.Free;
    Ini.Free;
  end;
end;

procedure Profile;
const
  Text = '; top comment'#13#10'top=before'#13#10'[Main]'#13#10'  Color = red   '#13#10'Q1 = "a b"'#13#10'Q2=''c d'''#13#10
    + 'Q3="e'#13#10'Q4=f"'#13#10'Q5="g" h'#13#10'Q6=""'#13#10'Q7="'#13#10'Q8= " i " '#13#10'Q9=''j"'#13#10'bare line'#13#10
    + '; comment=1'#13#10'# hash=2'#13#10'dup=1'#13#10'dup=2'#13#10'n=12abc'#13#10'=noname'#13#10'empty='#13#10#13#10
    + '[ Spaced ]'#13#10's=1'#13#10'[Tail] x'#13#10't=1'#13#10'[main]'#13#10'later=x'#13#10'[Empty]'#13#10#13#10'[Last]'#13#10'z=1';
var
  Path, Long: string;
  Ini: TIniFile;
  S: TStringList;
  I: Integer;
begin
  WriteLn('-- TIniFile');
  Path := TPath.Combine(Root, 'profile.ini');
  TFile.WriteAllText(Path, Text);
  Ini := TIniFile.Create(Path);
  S := TStringList.Create;
  try
    WriteLn(Ini.ReadString('Main', 'Color', '?'), '|', Ini.ReadString('Main', 'Q1', '?'), '|', Ini.ReadString('Main', 'Q2', '?'), '|', Ini.ReadString('Main', 'Q3', '?'), '|', Ini.ReadString('Main', 'Q4', '?'), '|', Ini.ReadString('Main', 'Q5', '?'), '|', Ini.ReadString('Main', 'Q6', '?'), '|', Ini.ReadString('Main', 'Q7', '?'), '|', Ini.ReadString('Main', 'Q8', '?'), '|', Ini.ReadString('Main', 'Q9', '?'), '|');
    WriteLn(Ini.ReadString('Main', 'bare line', '?'), '|', Ini.ReadString('Main', '; comment', '?'), '|', Ini.ReadString('Main', '# hash', '?'), '|', Ini.ReadString('Main', 'dup', '?'), '|', Ini.ReadString('Main', '', '?'), '|', Ini.ReadString('Main', 'empty', '?'), '|', Ini.ReadString('Main', 'missing', '  default  '), '|', Ini.ReadString('Spaced', 's', '?'), '|', Ini.ReadString(' Spaced ', 's', '?'), '|', Ini.ReadString('Tail', 't', '?'), '|', Ini.ReadString('Main', 'later', '?'), '|', Ini.ReadString('', 'top', '?'), '|', Ini.ReadString('Last', 'z', '?'), '|');
    WriteLn(Ini.ReadString(' Main ', ' Color ', '?'), '|', Ini.ReadString('MAIN', 'COLOR', '?'), '|', Ini.ReadInteger('Main', 'Q8', -1), ' ', Ini.ReadInteger('Main', 'n', -1), ' ', Ini.ReadBool('Main', 'dup', False), ' ', Ini.ReadBool('Main', 'n', False));
    S.Add('keep');
    Ini.ReadSections(S);
    WriteLn('sections ', Joined(S));
    S.Add('keep');
    Ini.ReadSection('Main', S);
    WriteLn('Main keys ', Joined(S));
    S.Add('keep');
    Ini.ReadSection('None', S);
    WriteLn('None keys ', Joined(S));
    S.Add('keep');
    Ini.ReadSectionValues('Main', S);
    WriteLn('Main values ', Joined(S));
    S.Clear;
    S.Add('keep');
    Ini.ReadSections('M', S);
    WriteLn('sections M ', Joined(S));
    S.Clear;
    Ini.ReadSubSections('', S);
    WriteLn('sub-sections ', Joined(S));
    WriteLn(Ini.SectionExists('Empty'), ' ', Ini.SectionExists('main'), ' ', Ini.SectionExists('Tail'), ' ', Ini.ValueExists('Main', 'bare line'), ' ', Ini.ValueExists('Main', 'empty'), ' ', Ini.ValueExists('Main', '; comment'));
    Ini.WriteString('Main', 'New', '  padded  ');
    Ini.WriteString('Empty', 'e', '1');
    Ini.WriteString('Spaced', 's2', '2');
    Ini.WriteString('Fresh', 'f', '3');
    Ini.WriteString('Main', 'Color', 'blue');
    Ini.WriteString('Main', 'dup', '3');
    Ini.WriteString('Main', ' sp ', 'x');
    Ini.WriteString('Main', 'bare line', 'y');
    WriteLn(FileText(Path));
    WriteLn(Ini.ReadString('Main', 'New', '?'), '|', Ini.ReadString('Main', 'sp', '?'), '|');
    Ini.DeleteKey('Main', 'dup');
    Ini.DeleteKey('Main', 'none');
    Ini.EraseSection('main');
    WriteLn(FileText(Path));
    Ini.EraseSection('Spaced');
    Ini.EraseSection('Last');
    WriteLn(FileText(Path));
    SetLength(Long, 3000);
    for I := 1 to 3000 do
      Long[I] := Char(Ord('a') + I mod 26);
    Ini.WriteString('L', 'long', Long);
    WriteLn(Length(Ini.ReadString('L', 'long', '')));
    TFile.WriteAllText(Path, '[A]'#13#10'a=1'#13#10#13#10'b=2'#13#10#13#10#13#10'[B]'#13#10'x=1'#13#10'[C]'#13#10#13#10'c=1');
    Ini.WriteString('A', 'n', '3');
    Ini.WriteString('C', 'n', '4');
    WriteLn(FileText(Path));
    Ini.EraseSection('A');
    Ini.EraseSection('C');
    WriteLn(FileText(Path));
    Ini.WriteString('B', 'x', '');
    Ini.WriteString('B', 'y', '');
    WriteLn(FileText(Path), ' ', Ini.ValueExists('B', 'x'), ' ', Ini.SectionExists('B'));
    Ini.DeleteKey('B', 'x');
    Ini.DeleteKey('B', 'y');
    WriteLn(FileText(Path), ' ', Ini.SectionExists('B'));
  finally
    S.Free;
    Ini.Free;
  end;
end;

procedure ProfileLists;
var
  Path: string;
  Ini: TIniFile;
  S: TStringList;
  B: TStringBuilder;
  I: Integer;
begin
  WriteLn('-- TIniFile''s long lists');
  Path := TPath.Combine(Root, 'long.ini');
  B := TStringBuilder.Create;
  try
    B.Append('[Big]'#13#10);
    for I := 1 to 1500 do
      B.Append('key').Append(I).Append('=v'#13#10);
    for I := 1 to 1500 do
      B.Append('[Section').Append(I).Append(']'#13#10);
    TFile.WriteAllText(Path, B.ToString);
  finally
    B.Free;
  end;
  Ini := TIniFile.Create(Path);
  S := TStringList.Create;
  try
    Ini.ReadSection('Big', S);
    WriteLn('keys ', S.Count, ' ', S[0], ' ', S[S.Count - 1]);
    Ini.ReadSections(S);
    WriteLn('sections ', S.Count, ' ', S[0], ' ', S[S.Count - 1]);
  finally
    S.Free;
    Ini.Free;
  end;
end;

procedure ProfileEncodings;
var
  Path: string;
  Ini: TIniFile;
begin
  WriteLn('-- TIniFile''s encodings');
  Path := TPath.Combine(Root, 'encoding.ini');
  if TFile.Exists(Path) then
    TFile.Delete(Path);
  Ini := TIniFile.Create(Path);
  try
    Ini.WriteString('S', 'k', #$E9 + #$20AC + #$0101);
    WriteLn(Hex(Path));
    TFile.WriteAllBytes(Path, TEncoding.UTF8.GetBytes('[S]'#13#10'k=' + #$E9));
    WriteLn(Codes(Ini.ReadString('S', 'k', '?')));
    TFile.WriteAllBytes(Path, TEncoding.UTF8.GetPreamble + TEncoding.UTF8.GetBytes('[S]'#13#10'k=' + #$E9));
    WriteLn(Codes(Ini.ReadString('S', 'k', '?')));
    Ini.WriteString('S', 'k', 'x');
    WriteLn(Hex(Path));
    TFile.WriteAllBytes(Path, TEncoding.Unicode.GetPreamble + TEncoding.Unicode.GetBytes('[S]'#13#10'k=' + #$E9 + #$0101));
    WriteLn(Codes(Ini.ReadString('S', 'k', '?')));
    Ini.WriteString('S', 'n', #$0101);
    WriteLn(Hex(Path));
  finally
    Ini.Free;
  end;
end;

procedure ProfileErrors;
var
  Ini: TIniFile;
  Path: string;
begin
  WriteLn('-- TIniFile''s errors');
  Ini := TIniFile.Create(TPath.Combine(Root, 'missing\x.ini'));
  try
    Attempt('EraseSection', procedure begin Ini.EraseSection('S'); end);
    Attempt('DeleteKey', procedure begin Ini.DeleteKey('S', 'k'); end);
    Attempt('UpdateFile', procedure begin Ini.UpdateFile; end);
    Attempt('WriteString', procedure begin Ini.WriteString('S', 'k', 'v'); end);
    Attempt('ReadString', procedure begin Write(Ini.ReadString('S', 'k', 'none'), ' '); end);
  finally
    Ini.Free;
  end;
  Path := TPath.Combine(Root, 'readonly.ini');
  TFile.WriteAllText(Path, '[S]'#13#10'k=1'#13#10);
  TFile.SetAttributes(Path, [TFileAttribute.faReadOnly]);
  Ini := TIniFile.Create(Path);
  try
    Attempt('read-only EraseSection', procedure begin Ini.EraseSection('None'); end);
    Attempt('read-only DeleteKey', procedure begin Ini.DeleteKey('S', 'k'); end);
    Attempt('read-only WriteString', procedure begin Ini.WriteString('S', 'k', '1'); end);
    Attempt('read-only UpdateFile', procedure begin Ini.UpdateFile; end);
  finally
    Ini.Free;
  end;
  TFile.SetAttributes(Path, []);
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
    WriteLn(L.IndexOf('GAMMA'), ' ', L.IndexOfName('ALPHA'));
    L.CaseSensitive := True;
    WriteLn('case-sensitive: ', L.IndexOf('GAMMA'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('ALPHA'), ' ', L.IndexOfName('alpha'), ' ', L.IndexOfName('BETA'), ' ', L.IndexOfName('Beta'));
    L.CaseSensitive := False;
    WriteLn('not again: ', L.IndexOf('GAMMA'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('ALPHA'), ' ', L.IndexOfName('alpha'));
    L.CaseSensitive := True;
    L.Add('x');
    WriteLn('case-sensitive, made again: ', L.IndexOf('GAMMA'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('ALPHA'), ' ', L.IndexOfName('alpha'));
    L.CaseSensitive := False;
    WriteLn('not, kept: ', L.IndexOf('GAMMA'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('ALPHA'), ' ', L.IndexOfName('alpha'), ' ', L.IndexOf('x'), ' ', L.IndexOf('X'));
    L.Add('y');
    WriteLn('not, made again: ', L.IndexOf('GAMMA'), ' ', L.IndexOf('gamma'), ' ', L.IndexOfName('ALPHA'), ' ', L.IndexOfName('alpha'));
    L.Add('d:4');
    WriteLn(L.IndexOfName('d'), ' ', L.IndexOfName('alpha'));
    L.NameValueSeparator := ':';
    WriteLn('separator: ', L.IndexOfName('d'), ' ', L.IndexOfName('alpha'), ' ', L.IndexOf('d:4'));
    L.Add('z');
    WriteLn('separator, made again: ', L.IndexOfName('d'), ' ', L.IndexOfName('alpha'));
    L.NameValueSeparator := '=';
    WriteLn('separator back: ', L.IndexOfName('d'), ' ', L.IndexOfName('alpha'));
  finally
    L.Free;
  end;
end;

begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-inilines-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Root);
  try
    MemLines;
    MemNames;
    MemLists;
    MemEncodings;
    Values;
    Binary;
    Profile;
    ProfileLists;
    ProfileEncodings;
    ProfileErrors;
    Hashed;
  finally
    TDirectory.Delete(Root, True);
  end;
end.

(* Output:
-- TMemIniFile lines
[[A]|k=1|# h=2|bare|sp=x y|=noname|dup=1|dup=2||[B]|b=1||[C]|[D|d=1|x]||[]|e=1|[E] tail|f=1||[T]|k=v|a=b = c|x=|]
sections [A|B|C||T]
A keys [k|# h|bare|sp||dup|dup]
A values [k=1|# h=2|bare|sp=x y|=noname|dup=1|dup=2]
1 ? ? 2 x y|noname 1 ? ? v b = c||
TRUE TRUE FALSE FALSE TRUE
TRUE TRUE TRUE TRUE FALSE FALSE FALSE
1 ? 1 ? 1
x y| padded | v |?|w||
-1 FALSE -1.0
[[A]|k=1|# h=2|bare=now|sp=x y|=noname|dup=3|dup=2| sp = padded |new= v | lead=w||[B]|b=1||[C]|[D|d=1|x]||[]|e=1|[E] tail|f=1||[T]|k=v|a=b = c|x=||[Z]|z=|]
[[A]|k=changed|# h=2|sp=x y|=noname|dup=2| sp = padded |new= v | lead=w||[B]|b=1||[C]|[D|d=1|x]||[]|e=1|[E] tail|f=1||[T]|k=v|a=b = c|x=||[Z]|z=|]
[A]/k=changed/# h=2/sp=x y/=noname/dup=2/ sp = padded /new= v / lead=w//[B]/b=1//[C]/[D/d=1/x]//[]/e=1/[E] tail/f=1//[T]/k=v/a=b = c/x=//[Z]/z=//
-- TMemIniFile names
? ? ?
[[S]|k=v|bare|bare=1|two=x|two|k=1=v|]
1=v v
[[S]|k=v|bare|bare=1|two=x|two|k=w|]
w v
[k|bare|bare|two|two|k|a|a] d
[k=v|bare=1|two|a=b=c|a=d]
[[S]|k=v|bare=1|two|a=b=c|a=d|z=f|]
-- TMemIniFile lists
ReadSections [A|A\B|A\X\Y|a\c|AB|A\|\Z|A\\Q|Cap]
ReadSection none []
ReadSectionValues none []
ReadSections A [keep|A|A\B|A\X\Y|a\c|AB|A\|A\\Q]
ReadSections empty [A|A\B|A\X\Y|a\c|AB|A\|\Z|A\\Q|Cap]
ReadSections A\X [A\X\Y]
ReadSubSections A [keep|B|c||]
ReadSubSections a recursive [B|X\Y|c|||\Q]
ReadSubSections empty [A|AB|Cap]
ReadSubSections empty recursive [A|A\B|A\X\Y|a\c|AB|A\|\Z|A\\Q|Cap]
ReadSubSections A\X [Y]
ReadSubSections Cap []
ReadSubSections A\ [||Q]
EStringListError String list does not allow duplicates
FALSE TRUE TRUE
? ? 1
case-sensitive ReadSections a [A\B|A\X\Y|a\c|AB|A\|A\\Q]
[[A\B]||[A\X\Y]||[a\c]||[AB]||[A\]||[\Z]||[A\\Q]||[Cap]|k=1|K=3||[New]|n=1||[cap]|k=2|]
1 1
FALSE FALSE FALSE TRUE
-- TMemIniFile encodings
UTF-8 without a mark: ANSI 5: 195 169 226 8218 172 -> 16: 5B 53 5D 0D 0A 6B 3D C3 A9 E2 82 AC 0D 0A 0D 0A
  written -> 13: 5B 53 5D 0D 0A 6B 3D 65 E9 0D 0A 0D 0A
UTF-8 with its mark: UTF8 1: 65 -> 15: EF BB BF 5B 53 5D 0D 0A 6B 3D 41 0D 0A 0D 0A
  written -> 17: EF BB BF 5B 53 5D 0D 0A 6B 3D 65 C3 A9 0D 0A 0D 0A
ANSI: ANSI 1: 233 -> 12: 5B 53 5D 0D 0A 6B 3D E9 0D 0A 0D 0A
  written -> 13: 5B 53 5D 0D 0A 6B 3D 65 E9 0D 0A 0D 0A
big-endian UTF-16: BigEndianUnicode 1: 65 -> 26: FE FF 00 5B 00 53 00 5D 00 0D 00 0A 00 6B 00 3D 00 41 00 0D 00 0A 00 0D 00 0A
  written -> 28: FE FF 00 5B 00 53 00 5D 00 0D 00 0A 00 6B 00 3D 00 65 00 E9 00 0D 00 0A 00 0D 00 0A
empty: ANSI 1: 63 -> 0:
  written -> 13: 5B 53 5D 0D 0A 6B 3D 65 E9 0D 0A 0D 0A
new: nil 1: 63 -> 0:
  written -> 13: 5B 53 5D 0D 0A 6B 3D 65 E9 0D 0A 0D 0A
new, UTF-8 given: UTF8 1: 63 -> 3: EF BB BF
  written -> 17: EF BB BF 5B 53 5D 0D 0A 6B 3D 65 C3 A9 0D 0A 0D 0A
new, ANSI given: ANSI 1: 63 -> 0:
  written -> 13: 5B 53 5D 0D 0A 6B 3D 65 E9 0D 0A 0D 0A
UTF-8 without a mark, UTF-8 given: UTF8 2: 233 8364 -> 19: EF BB BF 5B 53 5D 0D 0A 6B 3D C3 A9 E2 82 AC 0D 0A 0D 0A
  written -> 17: EF BB BF 5B 53 5D 0D 0A 6B 3D 65 C3 A9 0D 0A 0D 0A
UTF-8 with its mark, ANSI given: ANSI 1: 63 -> 0:
  written -> 13: 5B 53 5D 0D 0A 6B 3D 65 E9 0D 0A 0D 0A
UTF-8 set -> 16: EF BB BF 5B 53 5D 0D 0A 6B 3D C3 A9 0D 0A 0D 0A
nil set -> 12: 5B 53 5D 0D 0A 6B 3D E9 0D 0A 0D 0A
UTF-16 set -> 26: FF FE 5B 00 53 00 5D 00 0D 00 0A 00 6B 00 3D 00 E9 00 0D 00 0A 00 0D 00 0A 00
ANSI's best fit -> 13: 5B 53 5D 0D 0A 6B 3D 80 61 0D 0A 0D 0A
UpdateFile: EFCreateError Cannot create file "<root>\no\such.ini". The system cannot find the path specified
-- values read
[1] integer 1 Int64 1 Boolean TRUE TRUE real 1.000
[ 1] integer 1 Int64 1 Boolean TRUE TRUE real 1.000
[1 ] integer -7 Int64 -7 Boolean TRUE FALSE real 1.000
[ 1 ] integer -7 Int64 -7 Boolean TRUE FALSE real 1.000
[0] integer 0 Int64 0 Boolean FALSE FALSE real 0.000
[ 0] integer 0 Int64 0 Boolean FALSE FALSE real 0.000
[2] integer 2 Int64 2 Boolean TRUE TRUE real 2.000
[-1] integer -1 Int64 -1 Boolean TRUE TRUE real -1.000
[true] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[True] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[TRUE] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[false] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[False] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[yes] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[no] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[0x10] integer 16 Int64 16 Boolean TRUE TRUE real -7.000
[0X10] integer 16 Int64 16 Boolean TRUE TRUE real -7.000
[$10] integer 16 Int64 16 Boolean TRUE TRUE real -7.000
[ $10] integer 16 Int64 16 Boolean TRUE TRUE real -7.000
[x10] integer 16 Int64 16 Boolean TRUE TRUE real -7.000
[1e3] integer -7 Int64 -7 Boolean TRUE FALSE real 1000.000
[2.5] integer -7 Int64 -7 Boolean TRUE FALSE real 2.500
[ 2.5 ] integer -7 Int64 -7 Boolean TRUE FALSE real 2.500
[9999999999] integer -7 Int64 9999999999 Boolean TRUE FALSE real 9999999999.000
[<TAB>1] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
[+1] integer 1 Int64 1 Boolean TRUE TRUE real 1.000
[0x] integer -7 Int64 -7 Boolean TRUE FALSE real -7.000
5 TRUE 1.5
[11/9/2026] date 46335.0000 time 1.5000 date and time 46335.0000
[ 11/9/2026 ] date 46335.0000 time 1.5000 date and time 46335.0000
[bad] date 1.5000 time 1.5000 date and time 1.5000
[] date 1.5000 time 1.5000 date and time 1.5000
[1:02:03 PM] date 1.5000 time 0.5431 date and time 0.5431
[ 1:02:03 PM] date 1.5000 time 0.5431 date and time 0.5431
[11/9/2026 1:02:03 PM] date 1.5000 time 1.5000 date and time 46335.5431
  written [1]
  written [0]
  written [12/30/1899 1:02:03 PM]
  written [12/30/1899]
FALSE FALSE
[keep|One|one\Two|One\Two\Three]
[Two|Two\Three]
-- ReadBinaryStream
[0102] 0 bytes, at 0, TMemoryStream: 2, at 0: 01 02
[01020] 0 bytes, at 0, TMemoryStream: 2, at 0: 01 02
[0G02] 0 bytes, at 0, TMemoryStream: 2, at 0: 00 00
[0102GG] 0 bytes, at 0, TMemoryStream: 3, at 0: 01 02 00
[ab] 0 bytes, at 0, TMemoryStream: 1, at 0: AB
[ 0102] 0 bytes, at 0, TMemoryStream: 2, at 0: 00 00
[0102 ] 0 bytes, at 0, TMemoryStream: 2, at 0: 01 02
[] 0 bytes, at 0, TMemoryStream: 0, at 0:
[x] 0 bytes, at 0, TMemoryStream: 0, at 0:
[0x01] 0 bytes, at 0, TMemoryStream: 2, at 0: 00 00
[0102] 4 bytes, at 4, TMemoryStream: 2, at 4: E1 E2 E3 E4 01 02
[0102] 4 bytes, at 2, TMemoryStream: 2, at 2: E1 E2 01 02
[0102] 4 bytes, at 0, TMemoryStream: 4, at 0: 01 02 E3 E4
[010203040506] 4 bytes, at 2, TMemoryStream: 6, at 2: E1 E2 01 02 03 04 05 06
[01G2] 4 bytes, at 1, TMemoryStream: 3, at 1: E1 01 00 E4
[] 4 bytes, at 1, TMemoryStream: 0, at 1: E1 E2 E3 E4
[0102] 4 bytes, at 0, TStringStream: 4, at 0: 01 02 E3 E4
[0102] 4 bytes, at 0, TFileStream: 2, at 2: 01 02 E3 E4
[01G2] 4 bytes, at 2, TFileStream: 2, at 4: E1 E2 01 00
[010203040506] 4 bytes, at 2, TFileStream: 6, at 8: E1 E2 01 02 03 04 05 06
[] 4 bytes, at 2, TFileStream: 0, at 2: E1 E2 E3 E4
-- TIniFile
red|a b|c d|"e|f"|"g" h||"| i |'j"|
?|?|2|1|noname||  default|1|1|1|?|?|1|
red|red|-1 -1 TRUE FALSE
sections [Main|Spaced|Tail|main|Empty|Last]
Main keys [Color|Q1|Q2|Q3|Q4|Q5|Q6|Q7|Q8|Q9|# hash|dup|dup|n]
None keys []
Main values [Color=red|Q1=a b|Q2=c d|Q3="e|Q4=f"|Q5="g" h|Q6=|Q7="|Q8= i |Q9='j"|# hash=2|dup=1|dup=1|n=12abc]
sections M [keep|Main|main]
sub-sections [Main|Spaced|Tail|main|Empty|Last]
FALSE TRUE TRUE FALSE FALSE FALSE
; top comment/top=before/[Main]/  Color =blue   /Q1 = "a b"/Q2='c d'/Q3="e/Q4=f"/Q5="g" h/Q6=""/Q7="/Q8= " i " /Q9='j"/bare line/; comment=1/# hash=2/dup=3/dup=2/n=12abc/=noname/empty=/New=  padded  /sp=x/bare line=y//[ Spaced ]/s=1/s2=2/[Tail] x/t=1/[main]/later=x/[Empty]/e=1//[Last]/z=1/[Fresh]/f=3/
padded|x|
; top comment/top=before//[ Spaced ]/s=1/s2=2/[Tail] x/t=1/[main]/later=x/[Empty]/e=1//[Last]/z=1/[Fresh]/f=3/
; top comment/top=before//[Tail] x/t=1/[main]/later=x/[Empty]/e=1//[Fresh]/f=3/
2047
[A]/a=1//b=2/n=3///[B]/x=1/[C]//c=1/n=4/
//[B]/x=1/
//[B]/x=/y=/ TRUE TRUE
//[B]/ FALSE
-- TIniFile's long lists
keys 1500 key1 key1500
sections 1501 Big Section1500
-- TIniFile's encodings
12: 5B 53 5D 0D 0A 6B 3D E9 80 61 0D 0A
2: 195 169
1: 63
24: EF BB BF 5B 53 5D 0D 0A 6B 3D C3 A9 0D 0A 5B 53 5D 0D 0A 6B 3D 78 0D 0A
2: 233 257
34: FF FE 5B 00 53 00 5D 00 0D 00 0A 00 6B 00 3D 00 E9 00 01 01 0D 00 0A 00 6E 00 3D 00 01 01 0D 00 0A 00
-- TIniFile's errors
EraseSection: EIniFileException Unable to write to <root>\missing\x.ini
DeleteKey: done
UpdateFile: done
WriteString: EIniFileException Unable to write to <root>\missing\x.ini
none ReadString: done
read-only EraseSection: EIniFileException Unable to write to <root>\readonly.ini
read-only DeleteKey: done
read-only WriteString: EIniFileException Unable to write to <root>\readonly.ini
read-only UpdateFile: done
-- THashedStringList
2 0
case-sensitive: 2 -1 0 -1 1 -1
not again: 2 2 0 0
case-sensitive, made again: -1 2 -1 0
not, kept: -1 -1 -1 -1 -1 -1
not, made again: 2 2 0 0
-1 0
separator: -1 0 5
separator, made again: 5 -1
separator back: 5 -1
*)
