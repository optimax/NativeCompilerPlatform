program SystemClasses;
{ System.Classes and what it needs of SysUtils (TO-DO-PAS "Native Pascal: The Run-Time Library", its third part): TList,
  its notifications, sorts and assignments, objects as its items; TStringList: sorting, duplicates, Find, names and
  values, comma, delimited and line texts, notifications, owned objects, a custom sort, the invariant locale's order and
  the ordinal one, errors; TMemoryStream, TBytesStream, TStringStream and TFileStream; strings saved to files and loaded
  in encodings; the files' routines; TEncoding; AnsiCompareStr, AnsiCompareText and AnsiUpperCase; IsValidIdent;
  TPersistent's Assign; TComponent's owners, names and notifications; GetMem, ReallocMem and FreeMem; an overload beside
  an ancestor's, overrides of overloaded methods and a property written by one of them. }
uses
  SysUtils, Classes;

type
  TLoggedList = class(TList)
  protected
    procedure Notify(Ptr: Pointer; Action: TListNotification); override;
  end;

  TCounter = class
    Changes, Changings: Integer;
    procedure Changed(Sender: TObject);
    procedure Changing(Sender: TObject);
  end;

  TItem = class
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TPart = class(TComponent)
  protected
    procedure Notification(AComponent: TComponent; Operation: TOperation); override;
  public
    destructor Destroy; override;
  end;

  TColor3 = class(TPersistent)
  public
    R: Byte;
    procedure Assign(Source: TPersistent); override;
  end;

  TOther = class(TPersistent)
  protected
    procedure AssignTo(Dest: TPersistent); override;
  public
    Value: Byte;
  end;

var
  Log: string;

procedure TLoggedList.Notify(Ptr: Pointer; Action: TListNotification);
begin
  Log := Log + IntToStr(PInteger(Ptr)^);
  case Action of
    lnAdded: Log := Log + ' added; ';
    lnExtracted: Log := Log + ' extracted; ';
    lnDeleted: Log := Log + ' deleted; ';
  end;
end;

procedure TCounter.Changed(Sender: TObject);
begin
  Inc(Changes);
end;

procedure TCounter.Changing(Sender: TObject);
begin
  Inc(Changings);
end;

constructor TItem.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TItem.Destroy;
begin
  Log := Log + Name + ' freed; ';
  inherited Destroy;
end;

procedure TPart.Notification(AComponent: TComponent; Operation: TOperation);
begin
  inherited Notification(AComponent, Operation);
  if Operation = opRemove then
    Log := Log + Name + ' told ' + AComponent.Name + ' removed; ';
end;

destructor TPart.Destroy;
begin
  Log := Log + Name + ' freed; ';
  inherited Destroy;
end;

procedure TColor3.Assign(Source: TPersistent);
begin
  if Source is TColor3 then
    R := TColor3(Source).R
  else
    inherited Assign(Source);
end;

procedure TOther.AssignTo(Dest: TPersistent);
begin
  if Dest is TColor3 then
    TColor3(Dest).R := Value
  else
    inherited AssignTo(Dest);
end;

function CompareInts(Item1, Item2: Pointer): Integer;
begin
  Result := PInteger(Item1)^ - PInteger(Item2)^;
end;

function ByLength(List: TStringList; Index1, Index2: Integer): Integer;
begin
  Result := Length(List[Index1]) - Length(List[Index2]);
  if Result = 0 then
    Result := CompareStr(List[Index1], List[Index2]);
end;

function Sgn(X: Integer): Integer;
begin
  if X < 0 then
    Result := -1
  else if X > 0 then
    Result := 1
  else
    Result := 0;
end;

function Hex(const Bytes: TBytes): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Bytes) do
    Result := Result + IntToHex(Bytes[I], 2);
end;

function Joined(List: TStrings): string;
var
  S: string;
begin
  Result := '';
  for S in List do
    Result := Result + '[' + S + ']';
end;

function Ints(List: TList): string;
var
  P: Pointer;
begin
  Result := '';
  for P in List do
    Result := Result + IntToStr(PInteger(P)^) + ',';
end;

function GetModuleFileNameW(Module: THandle; Name: PChar; Size: Cardinal): Cardinal; stdcall; external 'kernel32.dll' name 'GetModuleFileNameW';

{ The program's own file's name (ParamStr(0) is not lowered yet), so that each build of the program has its own files. }
function ProgramName: string;
var
  Chars: array of Char;
begin
  SetLength(Chars, 1024);
  SetString(Result, PChar(@Chars[0]), GetModuleFileNameW(0, @Chars[0], 1024));
end;

function SizeOfFile(const Name: string): Int64;
var
  Stream: TFileStream;
begin
  Stream := TFileStream.Create(Name, fmOpenRead);
  try
    Result := Stream.Size;
  finally
    Stream.Free;
  end;
end;

procedure TestList;
var
  L: TLoggedList;
  Other: TList;
  N: array[0..5] of Integer;
  I: Integer;
  P: Pointer;
  Item: TItem;
begin
  for I := 0 to 5 do
    N[I] := I * 10;
  L := TLoggedList.Create;
  Log := '';
  L.Add(@N[1]);
  L.Add(@N[2]);
  L.Insert(0, @N[0]);
  L.Add(nil);
  L.Add(@N[3]);
  WriteLn(TrimRight(Log));
  WriteLn(L.Count, ' ', L.IndexOf(@N[2]), ' ', L.IndexOf(nil), ' ', L.IndexOf(@N[5]));
  Log := '';
  L.Pack;
  L.Exchange(0, 3);
  L.Move(3, 1);
  L.Remove(@N[1]);
  P := L.Extract(@N[2]);
  WriteLn(TrimRight(Log), ' ', PInteger(P)^, ' ', Ints(L), ' ', PInteger(L.First)^, ' ', PInteger(L.Last)^);
  L.Count := 4;
  WriteLn(L.Count, ' ', L[3] = nil, ' ', L.Capacity >= 4);
  L.Count := 2;
  Log := '';
  L.Add(@N[5]);
  L.Add(@N[4]);
  L.Sort(CompareInts);
  Write(Ints(L), ' ');
  L.SortList(
    function(Item1, Item2: Pointer): Integer
    begin
      Result := PInteger(Item2)^ - PInteger(Item1)^;
    end);
  WriteLn(Ints(L), ' ', TrimRight(Log));
  Other := TList.Create;
  Other.Add(@N[0]);
  Other.Add(@N[1]);
  Other.Add(@N[5]);
  Log := '';
  L.Assign(Other, laAnd);
  Write(Ints(L), ' ');
  L.Assign(Other, laOr);
  Write(Ints(L), ' ');
  Other.Add(@N[2]);
  L.Assign(Other, laXor);
  Write(Ints(L), ' ');
  L.Assign(Other, laDestUnique);
  Write(Ints(L), ' ');
  L.Assign(Other);
  Write(Ints(L), ' ');
  L.Assign(Other, laSrcUnique, nil);
  WriteLn('[', Ints(L), ']');
  WriteLn(TrimRight(Log));
  try
    L.Delete(7);
  except
    on E: EListError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  L.Add(@N[4]);
  L.Add(@N[3]);
  Log := '';
  L.Free;
  WriteLn(TrimRight(Log));
  { Objects as a list's pointers, and back. }
  Other.Clear;
  Log := '';
  Other.Add(TItem.Create('one'));
  Other.Add(TItem.Create('two'));
  Item := TItem(Other[1]);
  WriteLn(Item.Name, ' ', Other.IndexOf(Item), ' ', TObject(Other.First) is TItem);
  for P in Other do
    TObject(P).Free;
  WriteLn(TrimRight(Log));
  Other.Free;
end;

procedure TestStringList;
var
  S, NV, Q, D, T, O, C, A, U: TStringList;
  Counter: TCounter;
  I: Integer;
  Line: string;
  Found: Boolean;
  Arr: TArray<string>;
begin
  S := TStringList.Create;
  S.CaseSensitive := True;
  S.Add('pear');
  S.Add('Apple');
  S.Add('fig');
  S.Add('apple');
  S.Sorted := True;
  WriteLn(S.CommaText);
  S.Free;

  S := TStringList.Create;
  S.Sorted := True;
  S.Duplicates := dupIgnore;
  S.Add('delta');
  S.Add('Alpha');
  S.Add('charlie');
  S.Add('Bravo');
  S.Add('ALPHA');
  Write(S.CommaText, ' ', S.Count);
  Found := S.Find('CHARLIE', I);
  Write(' ', Found, ' ', I);
  Found := S.Find('beta', I);
  WriteLn(' ', Found, ' ', I, ' ', S.IndexOf('DELTA'), ' ', S.IndexOf('echo'));
  S.Duplicates := dupError;
  try
    S.Add('bravo');
  except
    on E: EStringListError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    S.Insert(0, 'x');
  except
    on E: EStringListError do
      WriteLn(E.Message);
  end;
  S.Duplicates := dupAccept;
  S.Add('BRAVO');
  Found := S.Find('bravo', I);
  WriteLn(S.CommaText, ' ', Found, ' ', I);
  try
    Line := S[10];
  except
    on E: EStringListError do
      WriteLn(E.Message);
  end;
  S.Free;

  NV := TStringList.Create;
  NV.Add('host=example.org');
  NV.Add('port=8080');
  NV.Add('plain');
  NV.Add('empty=');
  WriteLn(NV.Names[0], ' ', NV.Values['PORT'], ' [', NV.Names[2], '] [', NV.Values['empty'], '] ', NV.ValueFromIndex[1], ' ',
    NV.IndexOfName('Empty'));
  NV.Values['port'] := '443';
  NV.Values['user'] := 'ann';
  NV.Values['host'] := '';
  Write(NV.CommaText);
  NV.ValueFromIndex[1] := 'p';
  NV.AddPair('a', '1').AddPair('b', '2');
  WriteLn(' ', NV[1], ' ', NV.Count, ' ', NV.Values['b']);
  NV.Free;

  Q := TStringList.Create;
  Q.Add('one');
  Q.Add('two words');
  Q.Add('say "hi"');
  Q.Add('');
  Q.Add('a,b');
  WriteLn(Q.CommaText);
  Q.CommaText := Q.CommaText;
  WriteLn(Q.Count, ' ', Joined(Q));
  Q.CommaText := ' x y , z,';
  WriteLn(Q.Count, ' ', Joined(Q));
  Q.Clear;
  Q.Add('');
  WriteLn(Q.CommaText);
  Q.Free;

  D := TStringList.Create;
  D.Delimiter := ';';
  D.StrictDelimiter := True;
  D.DelimitedText := ' a b ;c;;"d;e"';
  WriteLn(D.Count, ' ', Joined(D), ' <', D.DelimitedText, '>');
  D.QuoteChar := '''';
  D.Clear;
  D.Add('it''s');
  D.Add('x');
  WriteLn(D.DelimitedText);
  D.Free;

  T := TStringList.Create;
  T.Text := 'one'#13#10'two'#10'three'#13'four'#13#10;
  Write(T.Count, ' ', T[3], ' ', Length(T.Text));
  T.TrailingLineBreak := False;
  Write(' ', Length(T.Text));
  T.LineBreak := '|';
  Write(' ', T.Text);
  T.Text := 'a|b||c';
  WriteLn(' ', T.Count, ' ', Joined(T));
  T.LineBreak := sLineBreak;
  T.TrailingLineBreak := True;
  Counter := TCounter.Create;
  T.OnChange := Counter.Changed;
  T.OnChanging := Counter.Changing;
  T.Add('x');
  T.BeginUpdate;
  T.Add('y');
  T.Add('z');
  T.Delete(0);
  T.EndUpdate;
  T.Text := 'p'#13#10'q';
  WriteLn(Counter.Changings, ' ', Counter.Changes, ' ', Joined(T));
  T.Free;
  Counter.Free;

  O := TStringList.Create(True);
  O.AddObject('a', TItem.Create('a'));
  O.AddObject('b', TItem.Create('b'));
  O.AddObject('c', TItem.Create('c'));
  Log := '';
  O.Delete(1);
  O.Move(1, 0);
  O.Exchange(0, 1);
  WriteLn(TrimRight(Log), ' ', O.CommaText, ' ', TItem(O.Objects[1]).Name, ' ', O.IndexOfObject(O.Objects[0]));
  Log := '';
  O.Free;
  WriteLn(TrimRight(Log));

  C := TStringList.Create;
  C.Add('ccc');
  C.Add('a');
  C.Add('bb');
  C.Add('aa');
  C.CustomSort(ByLength);
  Write(C.CommaText);
  A := TStringList.Create;
  A.Assign(C);
  Write(' ', A.Equals(C), ' ', A.Count);
  A.Add('d');
  Write(' ', A.Equals(C), ' ', A.Equals(TObject(A)), ' ', A.Equals(TObject(C)));
  Arr := A.ToStringArray;
  WriteLn(' ', Length(Arr), ' ', Arr[4]);
  A.Clear;
  A.AddStrings(C);
  WriteLn(A.CommaText);
  A.Free;
  C.Free;

  U := TStringList.Create;
  U.Add('b');
  U.Add('_x');
  U.Add('B2');
  U.Add('a');
  U.Add('10');
  U.Add('9');
  U.Sort;
  Write(U.CommaText);
  U.UseLocale := False;
  U.Sort;
  WriteLn(' ', U.CommaText);
  U.Free;
end;

procedure TestStreams;
var
  M, M2: TMemoryStream;
  BS: TBytesStream;
  SS: TStringStream;
  B: TBytes;
  I, J: Integer;
  S: string;
begin
  M := TMemoryStream.Create;
  I := 12345678;
  M.WriteBuffer(I, SizeOf(I));
  S := 'hi';
  M.WriteBuffer(PChar(S)^, Length(S) * SizeOf(Char));
  Write(M.Size, ' ', M.Position);
  M.Position := 0;
  J := 0;
  M.ReadBuffer(J, SizeOf(J));
  Write(' ', J);
  Write(' ', M.Read(J, 100));
  Write(' ', J = Ord('h') + Ord('i') shl 16);
  Write(' ', M.Read(J, 4));
  M.Seek(-2, soEnd);
  WriteLn(' ', M.Position);
  try
    M.ReadBuffer(J, 4);
  except
    on E: EReadError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  M.Size := 4;
  Write(M.Size, ' ', M.Position);
  M2 := TMemoryStream.Create;
  Write(' ', M2.CopyFrom(M, 0), ' ', M2.Size);
  M2.Position := 0;
  M2.ReadBuffer(J, 4);
  Write(' ', J);
  for I := 1 to 2500 do
    M2.WriteBuffer(I, 4);
  M2.Position := 10000;
  M2.ReadBuffer(J, 4);
  WriteLn(' ', M2.Size, ' ', J);
  M.Free;
  M2.Free;

  SetLength(B, 3);
  B[0] := 1;
  B[1] := 2;
  B[2] := 3;
  BS := TBytesStream.Create(B);
  Write(BS.Size);
  BS.Position := 3;
  I := 4;
  BS.WriteBuffer(I, 1);
  WriteLn(' ', BS.Size, ' ', Length(BS.Bytes) >= 4, ' ', BS.Bytes[3], ' ', B[2], ' ', Length(B));
  BS.Free;

  SS := TStringStream.Create('', TEncoding.UTF8);
  SS.WriteString('a' + #$E9);
  SS.WriteString('z');
  Write(SS.Size, ' ', Length(SS.DataString));
  SS.Position := 0;
  Write(' ', SS.ReadString(1));
  S := SS.ReadString(2);
  WriteLn(' ', Ord(S[1]), ' ', SS.ReadString(10), ' ', SS.ReadString(10) = '');
  SS.Free;
  SS := TStringStream.Create('abc');
  WriteLn(SS.DataString, ' ', SS.Size, ' ', SS.Encoding = TEncoding.Default);
  SS.Free;
end;

procedure TestFiles;
var
  Name, S: string;
  FS: TFileStream;
  SL: TStringList;
  I, J: Integer;
  H: THandle;
begin
  Name := ChangeFileExt(ProgramName, '.txt');
  FS := TFileStream.Create(Name, fmCreate);
  try
    I := 42;
    FS.WriteBuffer(I, 4);
    Write(FS.Size, ' ', FS.Position);
  finally
    FS.Free;
  end;
  WriteLn(' ', FileExists(Name), ' ', DirectoryExists(Name), ' ', DirectoryExists(ExtractFileDir(Name)), ' ', FileExists(Name + '.none'));
  FS := TFileStream.Create(Name, fmOpenReadWrite);
  FS.Seek(0, soEnd);
  I := 7;
  FS.WriteBuffer(I, 4);
  FS.Position := 0;
  FS.ReadBuffer(J, 4);
  Write(J, ' ', FS.Size);
  FS.Size := 4;
  WriteLn(' ', FS.Size, ' ', FS.FileName = Name);
  FS.Free;
  try
    FS := TFileStream.Create(Name + '.missing', fmOpenRead);
  except
    on E: EFOpenError do
      WriteLn(E.ClassName, ' ', Pos('Cannot create file "', E.Message) = 1, ' ', Pos('.missing". ', E.Message) > 0);
  end;

  SL := TStringList.Create;
  SL.Add('caf' + #$E9);
  SL.Add('x');
  SL.SaveToFile(Name, TEncoding.UTF8);
  Write(SizeOfFile(Name));
  SL.Clear;
  SL.LoadFromFile(Name);
  S := SL[0];
  Write(' ', SL.Count, ' ', Ord(S[4]), ' ', SL.Encoding = TEncoding.UTF8);
  SL.SaveToFile(Name);
  Write(' ', SizeOfFile(Name));
  SL.SaveToFile(Name, TEncoding.Unicode);
  Write(' ', SizeOfFile(Name));
  SL.LoadFromFile(Name);
  S := SL[0];
  WriteLn(' ', SL.Count, ' ', Ord(S[4]), ' ', SL.Encoding = TEncoding.Unicode);
  SL.Clear;
  SL.Add('abc');
  SL.Add('de');
  SL.SaveToFile(Name, TEncoding.ANSI);
  Write(SizeOfFile(Name));
  SL.WriteBOM := False;
  SL.SaveToFile(Name, TEncoding.UTF8);
  Write(' ', SizeOfFile(Name));
  SL.LoadFromFile(Name);
  WriteLn(' ', SL.CommaText, ' ', SL.Encoding = TEncoding.Default);
  SL.Free;
  WriteLn(DeleteFile(Name), ' ', FileExists(Name), ' ', DeleteFile(Name));

  H := FileCreate(Name);
  I := 99;
  Write(H <> THandle(-1), ' ', FileWrite(H, I, 4));
  FileClose(H);
  H := FileOpen(Name, fmOpenRead or fmShareDenyNone);
  Write(' ', FileSeek(H, 0, 2));
  FileSeek(H, 0, 0);
  J := 0;
  I := FileRead(H, J, 8);
  Write(' ', I, ' ', J);
  FileClose(H);
  Write(' ', FileOpen(Name + '.none', fmOpenRead) = THandle(-1));
  WriteLn(' ', RenameFile(Name, Name + '2'), ' ', FileExists(Name), ' ', DeleteFile(Name + '2'));
  WriteLn(ExtractFileName(ExpandFileName('sub\..\x.txt')), ' ',
    SameText(ExtractFilePath(ExpandFileName('x.txt')), IncludeTrailingPathDelimiter(GetCurrentDir)));
end;

procedure TestEncodings;
var
  B: TBytes;
  S: string;
  Enc: TEncoding;
begin
  B := TEncoding.UTF8.GetBytes('a' + #$E9 + #$20AC);
  Write(Length(B), ' ', Hex(B));
  S := TEncoding.UTF8.GetString(B);
  WriteLn(' ', Length(S), ' ', Ord(S[2]), ' ', Ord(S[3]), ' ', TEncoding.UTF8.GetByteCount(S), ' ', TEncoding.UTF8.GetCharCount(B));
  Write(Hex(TEncoding.Unicode.GetBytes('a' + #$E9)), ' ', Hex(TEncoding.BigEndianUnicode.GetBytes('a' + #$E9)));
  S := TEncoding.BigEndianUnicode.GetString(TEncoding.BigEndianUnicode.GetBytes('a' + #$E9));
  WriteLn(' ', Ord(S[2]), ' ', Hex(TEncoding.ASCII.GetBytes('a' + #$E9)), ' ',
    Hex(TEncoding.Convert(TEncoding.Unicode, TEncoding.UTF8, TEncoding.Unicode.GetBytes(#$E9))));
  WriteLn(Length(TEncoding.UTF8.GetPreamble), Length(TEncoding.Unicode.GetPreamble), Length(TEncoding.ANSI.GetPreamble), ' ',
    Hex(TEncoding.BigEndianUnicode.GetPreamble), ' ', TEncoding.UTF8.CodePage, ' ', TEncoding.Unicode.CodePage, ' ',
    TEncoding.Default = TEncoding.ANSI, ' ', TEncoding.ASCII.IsSingleByte, ' ', TEncoding.UTF8.IsSingleByte);
  SetLength(B, 4);
  B[0] := $EF;
  B[1] := $BB;
  B[2] := $BF;
  B[3] := $41;
  Enc := nil;
  Write(TEncoding.GetBufferEncoding(B, Enc), ' ', Enc = TEncoding.UTF8);
  B[0] := $41;
  Enc := nil;
  Write(' ', TEncoding.GetBufferEncoding(B, Enc), ' ', Enc = TEncoding.Default);
  Enc := TEncoding.Unicode;
  Write(' ', TEncoding.GetBufferEncoding(B, Enc), ' ', Enc = TEncoding.Unicode);
  Enc := TEncoding.GetEncoding(65001);
  WriteLn(' ', TEncoding.IsStandardEncoding(Enc), ' ', TEncoding.IsStandardEncoding(TEncoding.UTF8), ' ', Enc.CodePage, ' ',
    Enc.GetString(TEncoding.UTF8.GetBytes('ok')));
  Enc.Free;
  try
    TEncoding.UTF8.GetString(B, 2, 5);
  except
    on E: EEncodingError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn(Sgn(AnsiCompareStr('a', 'A')), ' ', AnsiCompareText('a', 'A'), ' ', Sgn(AnsiCompareText('apple', 'Banana')), ' ',
    Sgn(AnsiCompareStr(#$E9, 'f')), ' ', Sgn(CompareStr(#$E9, 'f')), ' ', AnsiSameText(#$C9 + 'COLE', #$E9 + 'cole'), ' ',
    Ord(AnsiUpperCase('a' + #$E9)[2]), ' ', AnsiLowerCase('ABC'), ' ', AnsiSameStr('a', 'A'));
  WriteLn(IsValidIdent('_a1'), ' ', IsValidIdent('1a'), ' ', IsValidIdent('a.b'), ' ', IsValidIdent('a.b', True), ' ',
    IsValidIdent('a..b', True), ' ', IsValidIdent(''), ' ', IsValidIdent('caf' + #$E9), ' ', IsValidIdent('a b'));
end;

procedure TestPersistent;
var
  C1, C2: TColor3;
  O: TOther;
begin
  C1 := TColor3.Create;
  C2 := TColor3.Create;
  O := TOther.Create;
  C1.R := 5;
  C2.Assign(C1);
  Write(C2.R);
  O.Value := 9;
  C2.Assign(O);
  WriteLn(' ', C2.R, ' ', C1.GetNamePath);
  try
    O.Assign(C1);
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
  try
    C1.Assign(nil);
  except
    on E: EConvertError do
      WriteLn(E.Message);
  end;
  C1.Free;
  C2.Free;
  O.Free;
end;

procedure TestComponents;
var
  Root, A, B, Loner: TComponent;
  Kind: TComponentClass;
begin
  Root := TPart.Create(nil);
  Root.Name := 'Root';
  A := TPart.Create(Root);
  A.Name := 'A';
  Kind := TPart;
  B := Kind.Create(Root);
  B.Name := 'B';
  B.Tag := 7;
  WriteLn(Root.ComponentCount, ' ', Root.Components[1].Name, ' ', B.ComponentIndex, ' ', Root.FindComponent('a') = A, ' ',
    B.Owner = Root, ' ', B.GetNamePath, ' ', B is TPart, ' ', B.Tag, ' ', Root.FindComponent('C') = nil);
  try
    B.Name := 'a';
  except
    on E: EComponentError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    A.Name := '1x';
  except
    on E: EComponentError do
      WriteLn(E.ClassName, ' ', A.Name);
  end;
  B.ComponentIndex := 0;
  Write(Root.Components[0].Name, ' ', A.ComponentIndex);
  Loner := TPart.Create(nil);
  Loner.Name := 'Loner';
  Loner.FreeNotification(A);
  WriteLn(' ', csFreeNotification in A.ComponentState, ' ', csDestroying in A.ComponentState);
  Log := '';
  A.Free;
  WriteLn(TrimRight(Log));
  Log := '';
  Root.Free;
  Loner.Free;
  WriteLn(TrimRight(Log));
end;

procedure TestMemory;
var
  P, Q: Pointer;
begin
  GetMem(P, 16);
  PInteger(P)^ := 5;
  ReallocMem(P, 100000);
  PByte(P)[99999] := 1;
  Write(PInteger(P)^);
  FreeMem(P);
  Q := nil;
  ReallocMem(Q, 8);
  PInt64(Q)^ := 7;
  Write(' ', PInt64(Q)^);
  ReallocMem(Q, 0);
  GetMem(P, 0);
  WriteLn(' ', Q = nil, ' ', P = nil);
end;

begin
  TestList;
  TestStringList;
  TestStreams;
  TestFiles;
  TestEncodings;
  TestPersistent;
  TestComponents;
  TestMemory;
end.
(* Output:
10 added; 20 added; 0 added; 30 added;
5 2 3 -1
10 deleted; 20 extracted; 20 30,0, 30 0
4 TRUE TRUE
0,30,40,50, 50,40,30,0, 50 added; 40 added;
50,0, 50,0,10, 20, 50,10,0, 0,10,50,20, []
30 deleted; 40 deleted; 10 added; 10 deleted; 0 deleted; 50 deleted; 20 added; 20 deleted; 50 added; 10 added; 0 added; 0 deleted; 10 deleted; 50 deleted; 0 added; 10 added; 50 added; 20 added; 20 deleted; 50 deleted; 10 deleted; 0 deleted;
EListError: List index out of bounds (7).  TLoggedList is empty
30 deleted; 40 deleted;
two 1 TRUE
one freed; two freed;
apple,Apple,fig,pear
Alpha,Bravo,charlie,delta 4 TRUE 2 FALSE 1 3 -1
EStringListError: String list does not allow duplicates
Operation not allowed on sorted list
Alpha,BRAVO,Bravo,charlie,delta TRUE 1
List index out of bounds (10).  TStringList range is 0..4
host 8080 [] [] 8080 3
port=443,plain,empty=,user=ann =p 6 2
one,"two words","say ""hi""",,"a,b"
5 [one][two words][say "hi"][][a,b]
4 [x][y][z][]
""
4 [ a b ][c][][d;e] < a b ;c;;"d;e">
'it''s';x
4 four 23 21 one|two|three|four 4 [a][b][][c]
3 3 [p][q]
b freed; a,c c 0
a freed; c freed;
a,aa,bb,ccc TRUE 4 FALSE TRUE FALSE 5 d
a,aa,bb,ccc
_x,10,9,a,b,B2 10,9,a,b,B2,_x
8 8 12345678 4 TRUE 0 6
EReadError: Stream read error
4 4 4 4 12345678 10004 2500
3 4 TRUE 4 3 3
4 3 a 233 z TRUE
abc 3 TRUE
4 4 TRUE FALSE TRUE FALSE
42 8 4 TRUE
EFOpenError TRUE TRUE
13 2 233 TRUE 13 20 2 233 TRUE
9 9 abc,de TRUE
TRUE FALSE FALSE
TRUE 4 4 4 99 TRUE TRUE FALSE TRUE
x.txt TRUE
6 61C3A9E282AC 3 233 8364 6 3
6100E900 006100E9 233 6165 C3A9
320 FEFF 65001 1200 TRUE TRUE FALSE
3 TRUE 0 TRUE 0 TRUE FALSE TRUE 65001 ok
EEncodingError: Invalid count (5)
-1 0 -1 -1 1 TRUE 201 abc FALSE
TRUE FALSE FALSE TRUE FALSE FALSE TRUE FALSE
5 9 TColor3
Cannot assign a TColor3 to a TOther
Cannot assign a nil to a TColor3
2 B 1 TRUE TRUE B TRUE 7 TRUE
EComponentError: A component named a already exists
EComponentError A
B 1 TRUE FALSE
A freed; Loner told A removed; A told A removed; B told A removed; Root told A removed;
Root freed; B freed; Loner freed;
5 7 TRUE TRUE
*)
