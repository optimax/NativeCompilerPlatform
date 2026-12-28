program SetLengthMoves;
{ SetLength of a dynamic array that nothing else holds resizes it in place, as Delphi does (TO-DO-PAS "Native Pascal:
  SetLength Moving Managed Records"): the elements it keeps moved, no operator called for them, those it drops finalized,
  those it adds initialized, the first first; of a shared array, a new one, the elements it keeps assigned into it without
  being initialized, as dcc64 37.0 assigns them (TO-DO-PAS "Native Pascal: A Dynamic Array of Managed Records Grown,
  Copied or Joined as dcc64"), the old one left to its other holder, even at the same length. Custom managed records
  traced (I for Initialize, F for Finalize, A for Assign, the record's serial number after it), a record whose field is
  one, strings, interfaces whose objects say when they go, an array in an object's field and in a global, an array of
  arrays, the same length and 0. dcc64 37.0's output. }
uses
  System.SysUtils;

type
  TTracked = record
    Id: Integer;
    Name: string;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [ref] Src: TTracked);
  end;

  TPair = record
    Count: Integer;
    Item: TTracked;
  end;

  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  THolder = class
    Items: TArray<TTracked>;
  end;

var
  Serial, Live: Integer;
  Log: string;
  Global: TArray<TTracked>;

procedure Note(const S: string);
begin
  if Log <> '' then
    Log := Log + ' ';
  Log := Log + S;
end;

procedure Show(const Title: string);
begin
  WriteLn(Title, ': ', Log);
  Log := '';
end;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Inc(Serial);
  Inc(Live);
  Dest.Id := Serial;
  Dest.Name := '';
  Note('I' + IntToStr(Dest.Id));
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  Dec(Live);
  Note('F' + IntToStr(Dest.Id));
end;

class operator TTracked.Assign(var Dest: TTracked; const [ref] Src: TTracked);
begin
  Dest.Name := Src.Name;
  Note('A' + IntToStr(Dest.Id) + '=' + IntToStr(Src.Id));
end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  Note('destroyed ' + Name);
  inherited;
end;

function Ids(const Items: TArray<TTracked>): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Items) do
    Result := Result + '[' + IntToStr(Items[I].Id) + Items[I].Name + ']';
end;

procedure Unshared;
var
  A: TArray<TTracked>;
begin
  SetLength(A, 3);
  A[0].Name := 'a';
  A[1].Name := 'b';
  A[2].Name := 'c';
  Show('made');
  SetLength(A, 5);
  Show('grown');
  WriteLn('ids: ', Ids(A));
  SetLength(A, 2);
  Show('shrunk');
  WriteLn('ids: ', Ids(A));
  SetLength(A, 2);
  Show('same length');
  SetLength(A, 0);
  Show('emptied');
  WriteLn('length: ', Length(A));
end;

procedure Shared;
var
  A, B: TArray<TTracked>;
begin
  SetLength(A, 2);
  A[0].Name := 'x';
  A[1].Name := 'y';
  B := A;
  Show('shared');
  SetLength(A, 1);
  Show('shrunk, shared');
  WriteLn('ids: ', Ids(A), ' ', Ids(B));
  B := nil;
  Show('old released');
  B := A;
  SetLength(A, 1);
  Show('same length, shared');
  WriteLn('ids: ', Ids(A), ' ', Ids(B));
  A := nil;
  Show('copy released');
  B := nil;
  Show('original released');
end;

procedure Pairs;
var
  P: TArray<TPair>;
begin
  SetLength(P, 1);
  P[0].Count := 7;
  Show('pairs');
  SetLength(P, 3);
  Show('pairs grown');
  WriteLn('counts: ', P[0].Count, ' ', P[2].Count);
  SetLength(P, 1);
  Show('pairs shrunk');
  P := nil;
  Show('pairs released');
end;

procedure Counted;
var
  S, T: TArray<string>;
  N, M: TArray<IInterface>;
begin
  SetLength(S, 2);
  S[0] := 'one';
  S[1] := IntToStr(2) + 'two';
  SetLength(S, 4);
  S[3] := 'four';
  WriteLn('strings: ', S[0], ',', S[1], ',', S[2], ',', S[3], ' ', Length(S));
  T := S;
  SetLength(S, 1);
  WriteLn('strings shared: ', Length(S), ' ', Length(T), ' ', T[1]);
  SetLength(N, 3);
  N[0] := TNoisy.Create('n0');
  N[1] := TNoisy.Create('n1');
  N[2] := TNoisy.Create('n2');
  SetLength(N, 1);
  Show('interfaces shrunk');
  M := N;
  SetLength(N, 0);
  Show('shared emptied');
  M := nil;
  Show('last holder gone');
end;

procedure Places;
var
  Holder: THolder;
  Grid: TArray<TArray<TTracked>>;
begin
  Holder := THolder.Create;
  SetLength(Holder.Items, 1);
  SetLength(Holder.Items, 2);
  Show('field');
  Holder.Free;
  Show('freed');
  SetLength(Global, 2);
  SetLength(Global, 1);
  Show('global');
  Global := nil;
  Show('global released');
  SetLength(Grid, 2, 1);
  Show('grid');
  SetLength(Grid, 1, 2);
  Show('grid resized');
  Grid := nil;
  Show('grid released');
end;

begin
  Unshared;
  Show('unshared ended');
  Shared;
  Show('shared ended');
  Pairs;
  Counted;
  Show('counted ended');
  Places;
  Show('places ended');
  WriteLn('live: ', Live);
end.

(* Output:
made: I1 I2 I3
grown: I4 I5
ids: [1a][2b][3c][4][5]
shrunk: F3 F4 F5
ids: [1a][2b]
same length: 
emptied: F1 F2
length: 0
unshared ended: 
shared: I6 I7
shrunk, shared: A0=6
ids: [0x] [6x][7y]
old released: F6 F7
same length, shared: A0=0
ids: [0x] [0x]
copy released: F0
original released: F0
shared ended: 
pairs: I8
pairs grown: I9 I10
counts: 7 0
pairs shrunk: F9 F10
pairs released: F8
strings: one,2two,,four 4
strings shared: 1 4 2two
interfaces shrunk: destroyed n1 destroyed n2
shared emptied: 
last holder gone: destroyed n0
counted ended: 
field: I11 I12
freed: F11 F12
global: I13 I14 F14
global released: F13
grid: I15 I16
grid resized: F16 I17
grid released: F15 F17
places ended: 
live: -2
*)
