program ManagedValues;
{ Custom managed records copied as Delphi copies them (TO-DO-PAS "Native Pascal: Custom Managed Records by Value"): a value
  parameter the routine's own copy (Initialize, Assign, Finalize at its end), const and var ones and an out one not
  copied, an out one's argument finalized and initialized by the caller before the call, as dcc64's is (TO-DO-PAS "Native
  Pascal: An out Parameter of a Counted Type Cleared Before the Call"); a function's result the caller's (TO-DO-PAS "Native
  Pascal: A Statement's Custom Managed Record Results Initialized When It Starts, as dcc64"), a local variable itself or
  else a temporary the statement begins when it starts and ends when it ends, assigned to the place; Exit with a value; a constructor called on the
  type, Default, class operators Implicit and Add making new records; a procedural value's, an anonymous method's and a
  virtual method's result; inline variables initialized where they are declared and finalized when their block ends; a
  property writing a managed field; a while loop's condition making one each time; a managed enumerator and a for-in loop
  assigning each element. Its output is dcc64 37.0's, but for Default(TTracked) assigned to a variable, where dcc64 begins
  one more temporary (an init line more, its serials one higher after it; the Language Reference's section 3.4, item 2). }
uses
  System.SysUtils;

type
  TTracked = record
    Value: Integer;
    Name: string;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [ref] Src: TTracked);
    class operator Implicit(N: Integer): TTracked;
    class operator Add(const A, B: TTracked): TTracked;
    constructor Create(N: Integer);
  end;

  THolder = record
    FItem: TTracked;
    property Item: TTracked read FItem write FItem;
  end;

  TCounter = record
    Index, Last: Integer;
    class operator Initialize(out Dest: TCounter);
    class operator Finalize(var Dest: TCounter);
    function MoveNext: Boolean;
    function GetCurrent: TTracked;
    property Current: TTracked read GetCurrent;
  end;

  TRange = record
    Count: Integer;
    function GetEnumerator: TCounter;
  end;

  TMaker = class
    function Make(N: Integer): TTracked; virtual;
  end;

  TMakeFunction = reference to function(N: Integer): TTracked;
  TMakeMethod = function(N: Integer): TTracked of object;

  EMine = class(Exception);

var
  Serial: Integer;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Inc(Serial);
  Dest.Value := Serial;
  Dest.Name := 'new';
  WriteLn('init ', Dest.Value);
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  WriteLn('final ', Dest.Value, ' ', Dest.Name);
end;

class operator TTracked.Assign(var Dest: TTracked; const [ref] Src: TTracked);
begin
  WriteLn('assign ', Src.Value, ' to ', Dest.Value);
  Dest.Name := Src.Name + '*';
end;

class operator TTracked.Implicit(N: Integer): TTracked;
begin
  WriteLn('implicit ', N, ' in ', Result.Value);
  Result.Name := 'i' + IntToStr(N);
end;

class operator TTracked.Add(const A, B: TTracked): TTracked;
begin
  WriteLn('add ', A.Value, ' ', B.Value, ' in ', Result.Value);
  Result.Name := A.Name + '+' + B.Name;
end;

constructor TTracked.Create(N: Integer);
begin
  WriteLn('create ', N, ' on ', Value);
  Name := 'c' + IntToStr(N);
end;

class operator TCounter.Initialize(out Dest: TCounter);
begin
  Dest.Index := 0;
  Dest.Last := 0;
  WriteLn('counter init');
end;

class operator TCounter.Finalize(var Dest: TCounter);
begin
  WriteLn('counter final at ', Dest.Index);
end;

function TCounter.MoveNext: Boolean;
begin
  Inc(Index);
  Result := Index <= Last;
end;

function TCounter.GetCurrent: TTracked;
begin
  Result.Name := 'e' + IntToStr(Index);
end;

function TRange.GetEnumerator: TCounter;
begin
  Result.Last := Count;
end;

function Make(N: Integer): TTracked;
begin
  WriteLn('make ', N, ' in ', Result.Value);
  Result.Name := 'm' + IntToStr(N);
end;

function Fails: TTracked;
begin
  WriteLn('fails in ', Result.Value);
  raise EMine.Create('no record');
end;

function Early(Leave: Boolean; const Given: TTracked): TTracked;
begin
  if Leave then
    Exit(Given);
  Result.Name := 'late';
end;

function TMaker.Make(N: Integer): TTracked;
begin
  WriteLn('maker ', N, ' in ', Result.Value);
  Result.Name := 'v' + IntToStr(N);
end;

procedure ByValue(V: TTracked);
begin
  WriteLn('by value ', V.Value, ' ', V.Name);
  V.Name := 'changed';
end;

procedure ByConst(const V: TTracked);
begin
  WriteLn('by const ', V.Value, ' ', V.Name);
end;

procedure ByVar(var V: TTracked);
begin
  V.Name := 'var';
end;

procedure ByOut(out V: TTracked);
begin
  V.Name := 'out';
end;

procedure Parameters;
var
  A: TTracked;
begin
  WriteLn('-- parameters');
  A.Name := 'a';
  ByValue(A);
  WriteLn('kept ', A.Name);
  ByConst(A);
  ByVar(A);
  ByOut(A);
  WriteLn('written ', A.Name);
end;

procedure Results;
var
  A: TTracked;
begin
  WriteLn('-- results');
  A := Make(1);
  WriteLn('assigned ', A.Value, ' ', A.Name);
  Make(2);
  WriteLn('discarded');
  ByValue(Make(3));
  WriteLn('length ', Length(Make(4).Name));
  try
    A := Fails;
  except
    on E: EMine do
      WriteLn('caught ', E.Message, ' ', A.Name);
  end;
  A := Early(True, A);
  WriteLn('early ', A.Name);
  A := Early(False, A);
  WriteLn('late ', A.Name);
end;

procedure Made;
var
  A, B, C: TTracked;
begin
  WriteLn('-- made');
  A := TTracked.Create(5);
  WriteLn('created ', A.Name);
  B := 7;
  WriteLn('implicit ', B.Name);
  C := A + B;
  WriteLn('sum ', C.Name);
  C := Default(TTracked);
  WriteLn('default ', C.Name);
end;

procedure Procedural;
var
  A: TTracked;
  Fn: TMakeFunction;
  Maker: TMaker;
  Method: TMakeMethod;
begin
  WriteLn('-- procedural');
  Fn := function(N: Integer): TTracked
    begin
      WriteLn('anonymous ', N, ' in ', Result.Value);
      Result.Name := 'f' + IntToStr(N);
    end;
  A := Fn(8);
  WriteLn('from anonymous ', A.Name);
  Maker := TMaker.Create;
  A := Maker.Make(9);
  WriteLn('from virtual ', A.Name);
  Method := Maker.Make;
  A := Method(10);
  WriteLn('from method ', A.Name);
  Maker.Free;
end;

procedure Inlines;
var
  I: Integer;
begin
  WriteLn('-- inline');
  for I := 1 to 2 do
  begin
    var V: TTracked;
    WriteLn('loop ', I, ' ', V.Value);
  end;
  begin
    var W := Make(11);
    WriteLn('given ', W.Name);
    var X: TTracked := W;
    var Y: TTracked := X;
    WriteLn('both ', X.Name, ' ', Y.Name);
  end;
  WriteLn('block done');
end;

procedure Properties;
var
  Holder: THolder;
begin
  WriteLn('-- property');
  Holder.Item := Make(12);
  WriteLn('held ', Holder.Item.Name);
end;

procedure Loops;
var
  I: Integer;
begin
  WriteLn('-- while');
  I := 0;
  while Make(I).Name <> 'm2' do
    Inc(I);
  WriteLn('stopped at ', I);
end;

procedure Enumerators;
var
  Range: TRange;
  Item: TTracked;
  Items: array[0..1] of TTracked;
begin
  WriteLn('-- for-in');
  Range.Count := 2;
  for Item in Range do
    WriteLn('item ', Item.Name);
  Items[0].Name := 'x';
  Items[1].Name := 'y';
  for Item in Items do
    WriteLn('element ', Item.Name);
end;

begin
  Parameters;
  Results;
  Made;
  Procedural;
  Inlines;
  Properties;
  Loops;
  Enumerators;
  WriteLn('done');
end.

(* Output:
init 1
-- parameters
init 2
assign 1 to 2
by value 2 a*
final 2 changed
kept a
by const 1 a
final 1 var
init 3
written out
final 3 out
init 4
-- results
make 1 in 4
assigned 4 m1
init 5
make 2 in 5
final 5 m2
discarded
init 6
make 3 in 6
init 7
assign 6 to 7
by value 7 m3*
final 7 changed
final 6 m3
init 8
length make 4 in 8
2
final 8 m4
fails in 4
caught no record m1
init 9
assign 4 to 9
assign 9 to 4
final 9 m1*
early m1**
init 10
assign 10 to 4
final 10 late
late late*
final 4 late*
init 11
init 12
init 13
-- made
init 14
create 5 on 14
assign 14 to 11
final 14 c5
created c5*
init 15
implicit 7 in 15
assign 15 to 12
final 15 i7
implicit i7*
add 11 12 in 13
sum c5*+i7*
init 16
assign 16 to 13
final 16 new
default new*
final 13 new*
final 12 i7*
final 11 c5*
init 17
-- procedural
anonymous 8 in 17
from anonymous f8
maker 9 in 17
from virtual v9
maker 10 in 17
from method v10
final 17 v10
-- inline
init 18
loop 1 18
final 18 new
init 19
loop 2 19
final 19 new
init 20
make 11 in 20
given m11
init 21
assign 20 to 21
init 22
assign 21 to 22
both m11* m11**
final 22 m11**
final 21 m11*
final 20 m11
block done
init 23
-- property
init 24
make 12 in 24
assign 24 to 23
final 24 m12
held m12*
final 23 m12*
-- while
init 25
make 0 in 25
final 25 m0
init 26
make 1 in 26
final 26 m1
init 27
make 2 in 27
final 27 m2
stopped at 2
init 28
init 29
init 30
-- for-in
counter init
item e1
item e2
counter final at 3
assign 29 to 28
element x*
assign 30 to 28
element y*
final 29 x
final 30 y
final 28 y*
done
*)
