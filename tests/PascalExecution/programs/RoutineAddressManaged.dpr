program RoutineAddressManaged;
{ The address of a routine of strings, dynamic arrays, interfaces, procedural values, variants, managed records and open
  arrays (TO-DO-PAS "Native Pascal: The Address of a Routine of Strings and Interfaces"), as dcc64 37.0 passes them: a
  string, a dynamic array, a plain procedural value, a reference to a routine and a COM interface by value or const as
  the one pointer that is the value; a Native Pascal interface, a method pointer, a variant and a record holding a string
  by value or const as the address of the caller's variable or copy, which the routine copies; var, out and const [Ref]
  parameters as their places' addresses; an open array and an array of const as the elements' address and High; a
  result of a counted type or a record of another size than 1, 2, 4 or 8 bytes where a hidden first parameter points.
  Routines of the program are called through a Pointer cast to a procedural type with a calling convention, through a
  procedural variable given a Pointer (@F := P), through a record's fields of such types (packed too), and through a
  TMethod whose code is a routine's address and whose data is the object the routine takes first; an external routine
  of a string through its address. What the routines store stays counted: a string kept from a value parameter, the
  objects behind interfaces freed once, the caller's values unchanged by a routine's own copies. }
uses
  System.SysUtils, System.Classes, Winapi.ActiveX;

type
  TNums = array of Integer;
  IName = interface
    ['{6E0C34B1-5D2A-4C3E-9B8F-1A2B3C4D5E6F}']
    function Name: string;
  end;
  TNamed = class(TInterfacedObject, IName)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Name: string;
  end;
  TPair = record
    S: string;
    N: Integer;
  end;
  TSmall = record
    S: string;
  end;
  TPlain = record
    A, B: Integer;
  end;
  TBig = record
    A, B, C, D: Integer;
  end;
  TShort = string[10];
  TProc1 = procedure(const S: string);
  TFunc1 = reference to function(X: Integer): Integer;
  TEvent = procedure(const S: string) of object;

  TStrFn = function(const A: string; B: string; var C: string; out D: string): string; stdcall;
  TArrFn = function(A: TNums; const B: TNums; var C: TNums): TNums; stdcall;
  TIntfFn = function(I: IName; const J: IName; var K: IName): IName; stdcall;
  TProcFn = function(P: TProc1; R: TFunc1; E: TEvent): TFunc1; stdcall;
  TVarFn = function(V: Variant; const W: Variant): Variant; stdcall;
  TRecFn = function(R: TPair; const Q: TSmall; P: TPlain): TPair; stdcall;
  TOpenFn = function(const A: array of Integer; B: array of string): Integer; stdcall;
  TConstFn = function(const Args: array of const): string; cdecl;
  TProcResFn = function(N: Integer): TProc1; stdcall;
  TEventResFn = function(N: Integer): TEvent; stdcall;
  TKeepFn = procedure(S: string; const R: string); stdcall;
  TRefFn = function(const [Ref] S: string; const [Ref] B: TBig): Integer; stdcall;
  TBigFn = function(B: TBig; const C: TBig; S: TShort): TBig; stdcall;
  TStreamFn = function(S: IStream; Count: Integer): string; stdcall;
  TLenFn = function(S: string): Integer; stdcall;

  THolder = record
    Tag: Integer;
    Str: TStrFn;
    Arr: TArrFn;
  end;
  TPacked = packed record
    Tag: Byte;
    Keep: TKeepFn;
  end;

  TListener = class
    Prefix: string;
    procedure Heard(const S: string);
  end;

  TStrEvent = procedure(const S: string; var Count: Integer; A: TNums; out T: string) of object;
  TListEvent = procedure(const A: array of string; P: TProc1; var Total: Integer) of object;

var
  Live: Integer;
  Listener: TListener;
  Kept, KeptR: string;

constructor TNamed.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  Inc(Live);
end;

destructor TNamed.Destroy;
begin
  Dec(Live);
  inherited;
end;

function TNamed.Name: string;
begin
  Result := FName;
end;

procedure TListener.Heard(const S: string);
begin
  WriteLn('  heard: ', Prefix, S);
end;

function Strs(const A: string; B: string; var C: string; out D: string): string; stdcall;
begin
  B := B + '+';
  WriteLn('  Strs: ', A, ' ', B, ' ', C);
  C := C + A;
  D := 'out:' + A;
  Result := A + B + C;
end;

function Arrs(A: TNums; const B: TNums; var C: TNums): TNums; stdcall;
var
  I: Integer;
begin
  WriteLn('  Arrs: ', Length(A), ' ', Length(B), ' ', Length(C));
  SetLength(C, Length(C) + 1);
  C[High(C)] := Length(A) * 10 + Length(B);
  SetLength(Result, Length(A) + Length(B));
  for I := 0 to High(A) do
    Result[I] := A[I];
  for I := 0 to High(B) do
    Result[Length(A) + I] := B[I];
end;

function Intfs(I: IName; const J: IName; var K: IName): IName; stdcall;
begin
  WriteLn('  Intfs: ', I.Name, ' ', J.Name, ' ', K.Name, ' live ', Live);
  K := TNamed.Create(I.Name + J.Name);
  Result := TNamed.Create('result');
end;

procedure Say(const S: string);
begin
  WriteLn('  say: ', S);
end;

function Procs(P: TProc1; R: TFunc1; E: TEvent): TFunc1; stdcall;
begin
  P('from Procs');
  WriteLn('  R(4) = ', R(4));
  E('event');
  Result := function(X: Integer): Integer
    begin
      Result := R(X) + 1000;
    end;
end;

function Vars(V: Variant; const W: Variant): Variant; stdcall;
begin
  WriteLn('  Vars: ', V, ' ', W);
  V := V + 1;
  Result := V + W;
end;

function Recs(R: TPair; const Q: TSmall; P: TPlain): TPair; stdcall;
begin
  R.S := R.S + '!';
  WriteLn('  Recs: ', R.S, ' ', R.N, ' ', Q.S, ' ', P.A, ' ', P.B);
  Result.S := Q.S + R.S;
  Result.N := R.N + P.A + P.B;
end;

function Opens(const A: array of Integer; B: array of string): Integer; stdcall;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to High(A) do
    Inc(Result, A[I]);
  B[0] := 'changed';
  Write('  Opens:');
  for I := 0 to High(B) do
    Write(' ', B[I]);
  WriteLn(' high ', High(A));
end;

function Consts(const Args: array of const): string; cdecl;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Args) do
    case Args[I].VType of
      vtInteger: Result := Result + 'i' + IntToStr(Args[I].VInteger) + ' ';
      vtUnicodeString: Result := Result + 's' + string(Args[I].VUnicodeString) + ' ';
      vtBoolean: Result := Result + 'b' + BoolToStr(Args[I].VBoolean, True) + ' ';
    else
      Result := Result + '? ';
    end;
end;

function ProcRes(N: Integer): TProc1; stdcall;
begin
  if N = 1 then Result := Say else Result := nil;
end;

function EventRes(N: Integer): TEvent; stdcall;
begin
  Result := Listener.Heard;
end;

procedure Keep(S: string; const R: string); stdcall;
begin
  Kept := S;
  KeptR := R;
  S := S + '-changed';
end;

function Refs(const [Ref] S: string; const [Ref] B: TBig): Integer; stdcall;
begin
  Result := Length(S) + B.A + B.D;
end;

function Bigs(B: TBig; const C: TBig; S: TShort): TBig; stdcall;
begin
  B.A := 100;
  Result.A := B.A + C.A;
  Result.B := B.B + C.B;
  Result.C := Length(S);
  Result.D := Ord(S[1]);
end;

function Streams(S: IStream; Count: Integer): string; stdcall;
var
  Buffer: array[0..15] of AnsiChar;
  Read: Longint;
begin
  FillChar(Buffer, SizeOf(Buffer), 0);
  S.Read(@Buffer, Count, @Read);
  Result := string(AnsiString(PAnsiChar(@Buffer[0]))) + ' ' + IntToStr(Read);
end;

function lstrlenW(S: string): Integer; stdcall; external 'kernel32.dll';

procedure Handler(Self: TObject; const S: string; var Count: Integer; A: TNums; out T: string);
begin
  WriteLn('  Handler: ', TListener(Self).Prefix, S, ' ', Count, ' ', Length(A));
  Inc(Count, Length(A));
  T := S + S;
end;

procedure ListHandler(Self: Pointer; const A: array of string; P: TProc1; var Total: Integer);
var
  I: Integer;
begin
  for I := 0 to High(A) do
  begin
    P(A[I]);
    Inc(Total, Length(A[I]));
  end;
end;

procedure TestPointers;
var
  P: Pointer;
  S, C, D: string;
  A, B, X: TNums;
  I, J, K, Res: IName;
  F: TFunc1;
  V: Variant;
  R: TPair;
  Q: TSmall;
  Pl: TPlain;
  Words: array[0..1] of string;
  SF: TStrFn;
  PR: TProc1;
  ER: TEvent;
  T: string;
  N: Integer;
begin
  WriteLn('pointers:');
  P := @Strs;
  S := 'b' + IntToStr(2);
  C := 'c';
  D := 'stale';
  T := TStrFn(P)('a', S, C, D);
  WriteLn('  -> ', T, ' ', S, ' ', C, ' ', D);
  @SF := P;
  T := SF('x', 'y', C, D);
  WriteLn('  -> ', T, ' ', C, ' ', D);
  A := TNums.Create(1, 2);
  B := TNums.Create(3);
  X := nil;
  A := TArrFn(@Arrs)(A, B, X);
  WriteLn('  -> ', Length(A), ' ', A[0], A[1], A[2], ' ', Length(X), ' ', X[0]);
  I := TNamed.Create('i');
  J := TNamed.Create('j');
  K := TNamed.Create('k');
  Res := TIntfFn(@Intfs)(I, J, K);
  WriteLn('  -> ', Res.Name, ' ', K.Name, ' live ', Live);
  Listener.Prefix := 'L:';
  F := function(X: Integer): Integer
    begin
      Result := X * X;
    end;
  F := TProcFn(@Procs)(Say, F, Listener.Heard);
  WriteLn('  -> F(3) = ', F(3));
  V := 5;
  V := TVarFn(@Vars)(V, 2.5);
  WriteLn('  -> ', V);
  R.S := 'r' + IntToStr(1);
  R.N := 7;
  Q.S := 'q';
  Pl.A := 10;
  Pl.B := 20;
  R := TRecFn(@Recs)(R, Q, Pl);
  WriteLn('  -> ', R.S, ' ', R.N);
  Words[0] := 'one';
  Words[1] := 'two';
  N := TOpenFn(@Opens)([1, 2, 3, 4], Words);
  WriteLn('  -> ', N, ' ', Words[0]);
  T := TConstFn(@Consts)([5, 'five', True]);
  WriteLn('  -> ', T);
  PR := TProcResFn(@ProcRes)(1);
  PR('returned');
  WriteLn('  -> ', Assigned(TProcResFn(@ProcRes)(2)));
  ER := TEventResFn(@EventRes)(0);
  ER('returned event');
  I := nil;
  J := nil;
  K := nil;
  Res := nil;
end;

procedure TestValues;
var
  S, T: string;
  B, C: TBig;
  Sh: TShort;
  Stream: TStringStream;
  Adapter: IStream;
  N: Integer;
begin
  WriteLn('values:');
  S := 'k' + IntToStr(1);
  T := 'r' + IntToStr(2);
  TKeepFn(@Keep)(S, T);
  S := 'other';
  T := 'other';
  WriteLn('  kept ', Kept, ' ', KeptR);
  B.A := 1;
  B.B := 2;
  B.C := 3;
  B.D := 4;
  N := TRefFn(@Refs)('abc', B);
  WriteLn('  refs ', N);
  C := B;
  Sh := 'short';
  B := TBigFn(@Bigs)(B, C, Sh);
  WriteLn('  big ', B.A, ' ', B.B, ' ', B.C, ' ', B.D);
  Stream := TStringStream.Create('streamed', TEncoding.ASCII);
  Adapter := TStreamAdapter.Create(Stream, soOwned);
  T := TStreamFn(@Streams)(Adapter, 6);
  WriteLn('  stream ', T);
  Adapter := nil;
  N := TLenFn(@lstrlenW)('four');
  WriteLn('  lstrlenW ', N);
end;

procedure TestFields;
var
  H: THolder;
  Pk: TPacked;
  C, D: string;
  X: TNums;
  T: string;
  N: Integer;
begin
  WriteLn('fields:');
  WriteLn('  sizes ', SizeOf(THolder), ' ', SizeOf(TPacked));
  H.Tag := 1;
  H.Str := Strs;
  H.Arr := @Arrs;
  WriteLn('  ', Assigned(H.Str), ' ', @H.Str = @Strs, ' ', @H.Arr = @Strs);
  C := 'c';
  T := H.Str('f', 'g', C, D);
  WriteLn('  -> ', T, ' ', C, ' ', D);
  X := TNums.Create(9);
  N := Length(H.Arr(X, nil, X));
  WriteLn('  -> ', N, ' ', Length(X));
  H.Str := TStrFn(@Strs);
  T := H.Str('h', '', C, D);
  WriteLn('  -> ', T);
  H.Str := nil;
  WriteLn('  ', Assigned(H.Str));
  Pk.Keep := Keep;
  Pk.Keep('packed', 'too');
  WriteLn('  kept ', Kept, ' ', KeptR);
end;

procedure TestMethods;
var
  M: TMethod;
  E: TStrEvent;
  L: TListEvent;
  Count: Integer;
  T: string;
begin
  WriteLn('methods:');
  M.Code := @Handler;
  M.Data := Listener;
  E := TStrEvent(M);
  Count := 1;
  T := 'stale';
  E('hi', Count, TNums.Create(1, 2, 3), T);
  WriteLn('  -> ', Count, ' ', T);
  M.Code := @ListHandler;
  M.Data := nil;
  L := TListEvent(M);
  Count := 0;
  L(['ab', 'cde'], Say, Count);
  WriteLn('  -> ', Count);
end;

begin
  Listener := TListener.Create;
  TestPointers;
  WriteLn('live ', Live);
  TestValues;
  TestFields;
  TestMethods;
  Listener.Free;
end.

(* Output:
pointers:
  Strs: a b2+ c
  -> ab2+ca b2 ca out:a
  Strs: x y+ ca
  -> xy+cax cax out:x
  Arrs: 2 1 0
  -> 3 123 1 21
  Intfs: i j k live 3
  -> result ij live 4
  say: from Procs
  R(4) = 16
  heard: L:event
  -> F(3) = 1009
  Vars: 5 2.5
  -> 8.5
  Recs: r1! 7 q 10 20
  -> qr1! 37
  Opens: changed two high 3
  -> 10 one
  -> i5 sfive bTrue 
  say: returned
  -> FALSE
  heard: L:returned event
live 0
values:
  kept k1 r2
  refs 8
  big 101 4 5 115
  stream stream 6
  lstrlenW 4
fields:
  sizes 24 9
  TRUE TRUE FALSE
  Strs: f g+ c
  -> fg+cf cf out:f
  Arrs: 1 0 1
  -> 1 2
  Strs: h + cf
  -> h+cfh
  FALSE
  kept packed too
methods:
  Handler: L:hi 1 3
  -> 4 hihi
  say: ab
  say: cde
  -> 5
*)
