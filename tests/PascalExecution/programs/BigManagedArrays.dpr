program BigManagedArrays;
{ A static array of more than 4096 custom managed records, whose struct holds its elements in parts (Lowerer.StaticArrays.cs'
  ArrayStruct), initialized, assigned and finalized as a smaller one is, as dcc64 37.0 does it (TO-DO-PAS "Native Pascal: A
  Static Array of More Than 4096 Managed Records"; Lowerer.ManagedRecords.cs' EachElement, ElementLoop): locals, a global,
  one of two dimensions, a record's field, assignment, a value parameter, an out parameter, a function's result, New and
  Dispose, Initialize and Finalize, a dynamic array of them grown, copied and released. Each line is what the operators
  did, I for Initialize, F for Finalize and A for Assign, the record's serial number after it and its text, the first and
  the last of them. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Inits, Finals, Assigns: Integer;
  First, Last: string;

type
  TR = record
    N: Integer;
    S: string;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
    class operator Assign(var Dest: TR; const [ref] Src: TR);
  end;

  TBig = array[1..5000] of TR;
  TBigger = array[0..4096] of TR;
  PBig = ^TBig;
  TBox = record
    Tag: Integer;
    Big: TBig;
    Name: string;
  end;
  TGrid = array[0..99, 0..49] of TR;

var
  Serial: Integer;
  G: TBig;

procedure Event(const S: string);
begin
  if First = '' then First := S;
  Last := S;
end;

class operator TR.Initialize(out R: TR);
begin
  Inc(Serial);
  R.N := Serial;
  R.S := '';
  Inc(Inits);
  Event('I' + IntToStr(R.N));
end;

class operator TR.Finalize(var R: TR);
begin
  Inc(Finals);
  Event('F' + IntToStr(R.N) + R.S);
end;

class operator TR.Assign(var Dest: TR; const [ref] Src: TR);
begin
  Inc(Assigns);
  Event('A' + IntToStr(Dest.N) + '=' + IntToStr(Src.N) + Src.S);
  Dest.S := Src.S;
end;

procedure Line(const What: string);
begin
  WriteLn(What, ': I', Inits, ' F', Finals, ' A', Assigns, ' first ', First, ' last ', Last);
  Inits := 0;
  Finals := 0;
  Assigns := 0;
  First := '';
  Last := '';
end;

procedure Locals;
var
  A, B: TBig;
begin
  Line('locals begun');
  A[1].S := 'a';
  A[5000].S := 'z';
  B := A;
  Line('B := A');
  WriteLn(B[1].S, B[5000].S, B[4097].N, ' ', SizeOf(TBig));
end;

procedure Bigger;
var
  C: TBigger;
begin
  Line('bigger begun');
  C[4096].S := 'c';
  WriteLn(C[4096].S, C[4096].N);
end;

procedure Dynamic;
var
  Arr: TArray<TBig>;
  Copied: TArray<TBig>;
begin
  SetLength(Arr, 2);
  Line('SetLength(Arr, 2)');
  Arr[1][5000].S := 'y';
  Copied := Copy(Arr, 1, 1);
  Line('Copy(Arr, 1, 1)');
  WriteLn(Copied[0][5000].S);
  Arr := nil;
  Line('Arr nil');
  Copied := nil;
  Line('Copied nil');
end;

procedure ByValue(V: TBig);
begin
  Line('in ByValue');
  WriteLn(V[5000].S);
end;

procedure Values;
var
  A: TBig;
begin
  Line('values begun');
  A[5000].S := 'v';
  ByValue(A);
  Line('ByValue(A)');
end;

procedure MakeOut(out B: TBig);
begin
  Line('in MakeOut');
  B[5000].S := 'o';
end;

function MakeBig: TBig;
begin
  Line('in MakeBig');
  Result[1].S := 'r';
end;

procedure Outs;
var
  A: TBig;
begin
  Line('outs begun');
  A[2].S := 'x';
  MakeOut(A);
  Line('MakeOut(A)');
  WriteLn(A[5000].S, A[2].S);
  A := MakeBig;
  Line('A := MakeBig');
  WriteLn(A[1].S);
end;

procedure Pointers;
var
  P: PBig;
begin
  New(P);
  Line('New(P)');
  P^[3].S := 'p';
  Dispose(P);
  Line('Dispose(P)');
end;

procedure Explicit;
var
  A: TBig;
begin
  Line('explicit begun');
  A[4].S := 'e';
  Finalize(A);
  Line('Finalize(A)');
  Initialize(A);
  Line('Initialize(A)');
end;

procedure Boxes;
var
  X, Y: TBox;
begin
  Line('boxes begun');
  X.Big[5000].S := 'b';
  X.Name := 'n';
  Y := X;
  Line('Y := X');
  WriteLn(Y.Big[5000].S, Y.Name);
end;

procedure Grids;
var
  A, B: TGrid;
begin
  Line('grids begun');
  A[99, 49].S := 'g';
  B := A;
  Line('B := A');
  WriteLn(B[99, 49].S, B[99, 49].N);
end;

begin
  Line('program begun');
  G[1].S := 'G';
  Locals;
  Line('locals ended');
  Bigger;
  Line('bigger ended');
  Dynamic;
  Line('dynamic ended');
  Values;
  Line('values ended');
  Outs;
  Line('outs ended');
  Pointers;
  Explicit;
  Line('explicit ended');
  Boxes;
  Line('boxes ended');
  Grids;
  Line('grids ended');
end.

(* Output:
program begun: I5000 F0 A0 first I1 last I5000
locals begun: I10000 F0 A0 first I5001 last I15000
B := A: I0 F0 A5000 first A10001=5001a last A15000=10000z
az14097 80000
locals ended: I0 F10000 A0 first F10001a last F10000z
bigger begun: I4097 F0 A0 first I15001 last I19097
c19097
bigger ended: I0 F4097 A0 first F15001 last F19097c
SetLength(Arr, 2): I10000 F0 A0 first I19098 last I29097
Copy(Arr, 1, 1): I0 F0 A5000 first A0=24098 last A0=29097y
y
Arr nil: I0 F10000 A0 first F19098 last F29097y
Copied nil: I0 F5000 A0 first F0 last F0y
dynamic ended: I0 F0 A0 first  last 
values begun: I5000 F0 A0 first I29098 last I34097
in ByValue: I5000 F0 A5000 first I34098 last A39097=34097v
v
ByValue(A): I0 F5000 A0 first F34098 last F39097v
values ended: I0 F5000 A0 first F29098 last F34097v
outs begun: I5000 F0 A0 first I39098 last I44097
in MakeOut: I5000 F5000 A0 first F39098 last I49097
MakeOut(A): I0 F0 A0 first  last 
o
in MakeBig: I5000 F0 A0 first I49098 last I54097
A := MakeBig: I0 F5000 A5000 first A44098=49098r last F54097
r
outs ended: I0 F5000 A0 first F44098r last F49097
New(P): I5000 F0 A0 first I54098 last I59097
Dispose(P): I0 F5000 A0 first F54098 last F59097
explicit begun: I5000 F0 A0 first I59098 last I64097
Finalize(A): I0 F5000 A0 first F59098 last F64097
Initialize(A): I5000 F0 A0 first I64098 last I69097
explicit ended: I0 F5000 A0 first F64098 last F69097
boxes begun: I10000 F0 A0 first I69098 last I79097
Y := X: I0 F0 A5000 first A74098=69098 last A79097=74097b
bn
boxes ended: I0 F10000 A0 first F74098 last F74097b
grids begun: I10000 F0 A0 first I79098 last I89097
B := A: I0 F0 A5000 first A84098=79098 last A89097=84097g
g89097
grids ended: I0 F10000 A0 first F84098 last F84097g
*)
