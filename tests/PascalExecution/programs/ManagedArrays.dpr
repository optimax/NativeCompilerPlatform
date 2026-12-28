program ManagedArrays;
{ Dynamic arrays of custom managed records (TO-DO-PAS "Platform: Array Elements Finalized by the Frontend", "Native
  Pascal: A Dynamic Array of Managed Records Grown, Copied or Joined as dcc64"): each element a new array takes from
  another array assigned into it by Assign without being initialized (SetLength's of a shared array, Copy's, +'s), each
  it adds initialized (SetLength's, Insert's, a list's, whose elements are then assigned), never a copy of its bits; + to,
  Insert into and Delete from an array that nothing else holds in place, its elements moved by Assign; each element ended
  by its Finalize when its array's last reference goes (an assignment, nil, SetLength's old array, a routine's end, an
  object's Free, the program's end); SetLength moves the elements of an array that nothing else holds, as Delphi does; a
  record whose field is managed, and a static array of them, as elements; for-in loops; an open array of them; an array
  of arrays. Each line is what the operators did, I for Initialize, F for Finalize and A for Assign, the record's serial
  number after it (in lower case for TLone, a record of no dynamic array, only of an open array's list). The output is
  dcc64 37.0's but for an open array's list ("open list", "lone list"), whose elements npas copies into an array it makes,
  where dcc64 passes their bits and calls no operator (the Language Reference's section 16, item 223), and the serial
  numbers after it. }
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

  TTwo = array[0..1] of TTracked;

  { Of no dynamic array: only in an open array's list. }
  TLone = record
    Id: Integer;
    class operator Initialize(out Dest: TLone);
    class operator Finalize(var Dest: TLone);
    class operator Assign(var Dest: TLone; const [ref] Src: TLone);
  end;

  THolder = class
    Items: TArray<TTracked>;
  end;

var
  Serial, Live: Integer;
  Log: string;
  Kept: TArray<TTracked>;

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

class operator TLone.Initialize(out Dest: TLone);
begin
  Inc(Serial);
  Inc(Live);
  Dest.Id := Serial;
  Note('i' + IntToStr(Dest.Id));
end;

class operator TLone.Finalize(var Dest: TLone);
begin
  Dec(Live);
  Note('f' + IntToStr(Dest.Id));
end;

class operator TLone.Assign(var Dest: TLone; const [ref] Src: TLone);
begin
  Note('a' + IntToStr(Dest.Id) + '=' + IntToStr(Src.Id));
end;

function Lones(const Items: array of TLone): Integer;
begin
  Result := Length(Items);
end;

procedure Lone;
var
  L: TLone;
begin
  Show('lone');
  WriteLn('lone open: ', Lones([L, L]));
  Show('lone list');
end;

function Names(const Items: TArray<TTracked>): string;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(Items) do
    Result := Result + '[' + Items[I].Name + ']';
end;

{ An open array of them: a list's elements copied into it (Initialize and Assign), ended with the array the lowering
  makes, which its statement releases when it ends, where dcc64 37.0 passes their bits (the Language Reference's section
  16, item 223); a dynamic array's own elements, which the call holds no reference to, as Delphi passes them (TO-DO-PAS
  "Native Pascal: Temporaries Released at the Statement's End"). }
function Count(const Items: array of TTracked): Integer;
begin
  Result := Length(Items);
end;

procedure Lengths;
var
  A, B: TArray<TTracked>;
begin
  SetLength(A, 2);
  Show('set length 2');
  A[0].Name := 'x';
  A[1].Name := 'y';
  B := A;
  Show('shared');
  SetLength(A, 3);
  Show('grown, shared');
  WriteLn('names: ', Names(A), ' ', Names(B));
  B := nil;
  Show('old released');
  SetLength(A, 1);
  Show('shrunk');
  SetLength(A, 2);
  Show('grown, unshared');
  WriteLn('names: ', Names(A));
  A := nil;
  Show('nil');
end;

procedure Copies;
var
  A, B, C: TArray<TTracked>;
  V: TTracked;
begin
  Show('local');
  V.Name := 'v';
  A := [V, V];
  Show('list');
  B := Copy(A, 1, 1);
  Show('copied');
  C := A + B;
  Show('joined');
  WriteLn('names: ', Names(C), ' ', Length(C));
  Delete(C, 0, 2);
  Show('deleted');
  Insert(V, C, 0);
  Show('inserted');
  WriteLn('names: ', Names(C), ' ', Length(C));
  A[0] := V;
  Show('element assigned');
  V := A[1];
  Show('element read');
end;

procedure Loops;
var
  A: TArray<TTracked>;
  Item: TTracked;
  N: Integer;
begin
  SetLength(A, 2);
  Show('loop array');
  N := 0;
  for Item in A do
    Inc(N);
  Show('for-in ' + IntToStr(N));
  WriteLn('open: ', Count([A[0], A[1]]));
  Show('open list');
end;

procedure Holders;
var
  Holder: THolder;
  Pairs: TArray<TPair>;
  Twos: TArray<TTwo>;
  Grid: TArray<TArray<TTracked>>;
begin
  Holder := THolder.Create;
  SetLength(Holder.Items, 1);
  Show('field');
  Holder.Free;
  Show('freed');
  SetLength(Pairs, 2);
  Show('pairs');
  Pairs := nil;
  Show('pairs released');
  SetLength(Twos, 1);
  Show('static arrays');
  Twos := nil;
  Show('static arrays released');
  SetLength(Grid, 2, 1);
  Show('grid');
end;

procedure OpenOfArray;
var
  A: TArray<TTracked>;
begin
  SetLength(A, 2);
  A[0].Name := 'p';
  Show('array for an open array');
  WriteLn('open array: ', Count(A), ' ', Names(A));
  A := nil;
  Show('its last reference gone');
end;

begin
  Lengths;
  Copies;
  Show('copies ended');
  Loops;
  Show('loops ended');
  Holders;
  Show('holders ended');
  Lone;
  Show('lone ended');
  OpenOfArray;
  Show('open array ended');
  SetLength(Kept, 2);
  Show('global');
  Kept := nil;
  Show('global released');
  WriteLn('live: ', Live);
end.

(* Output:
set length 2: I1 I2
shared: 
grown, shared: A0=1 A0=2 I3
names: [x][y][] [x][y]
old released: F1 F2
shrunk: F0 F3
grown, unshared: I4
names: [x][]
nil: F0 F4
local: I5
list: I6 I7 A6=5 A7=5
copied: A0=7
joined: A0=6 A0=7 I8 A8=0
names: [v][v][v] 3
deleted: A0=8 F0 F8
inserted: I9 A9=0 A0=5
names: [v][v] 2
element assigned: A6=5
element read: A5=7
copies ended: F5 F0 F9 F0 F6 F7
loop array: I10 I11 I12
for-in 2: A10=11 A10=12
open: 2
open list: I13 I14 A13=11 A14=12 F13 F14
loops ended: F10 F11 F12
field: I15
freed: F15
pairs: I16 I17
pairs released: F16 F17
static arrays: I18 I19
static arrays released: F18 F19
grid: I20 I21
holders ended: F20 F21
lone: i22
lone open: 2
lone list: i23 i24 a23=22 a24=22 f23 f24
lone ended: f22
array for an open array: I25 I26
open array: 2 [p][]
its last reference gone: F25 F26
open array ended: 
global: I27 I28
global released: F27 F28
live: -5
*)
