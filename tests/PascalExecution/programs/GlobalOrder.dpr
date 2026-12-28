program GlobalOrder;

{ The order of globals' Initialize and finalization, as dcc64 37.0 runs them (TO-DO-PAS "Native Pascal: Managed Global
  Records Finalized in Declaration Order"): each unit, the program as the last, runs its class constructors, then its
  globals' Initialize in the order they are declared, then its initialization section; at the end, the program first,
  each runs its finalization section, then finalizes its globals in the order they are declared, then runs its class
  destructors. A value is finalized as a whole: its record's own Finalize, then its fields from the last, a static
  array's elements from the first, each interface released in its place among them; so are a local's and an out
  argument's. }

{$APPTYPE CONSOLE}

uses
  GlobalOrderFirst, GlobalOrderSecond;

type
  THolder = record
    Intf: IInterface;
    Inner: TTracked;
  end;

  TOuter = record
    I0: IInterface;
    M: TMixed;
    class operator Finalize(var R: TOuter);
  end;

  TPlain = record
    I1: IInterface;
    S: string;
    I2: IInterface;
  end;

  TArr = array[0..2] of TTracked;

  TProgramSpecial = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

class operator TOuter.Finalize(var R: TOuter);
begin
  WriteLn('outer fin');
end;

class constructor TProgramSpecial.Create;
begin
  WriteLn('program class constructor');
end;

class destructor TProgramSpecial.Destroy;
begin
  WriteLn('program class destructor');
end;

class procedure TProgramSpecial.Touch;
begin
end;

procedure Locals;
var
  L: TMixed;
  LA: array[0..2] of TTracked;
begin
  L.I1 := TNoisy.Create(31);
  L.T1.Tag := 32;
  L.I2 := TNoisy.Create(33);
  L.T2.Tag := 34;
  LA[0].Tag := 35;
  LA[1].Tag := 36;
  LA[2].Tag := 37;
  WriteLn('locals end');
end;

procedure TakeArr(out A: TArr);
begin
  WriteLn('in TakeArr');
end;

var
  A: TTracked;
  I1: IInterface;
  C, D: TTracked;
  H: THolder;
  O: TOuter;
  Arr: array[0..1] of TMixed;
  OutArr: TArr;
  P: TPlain;
  PA: array[0..1] of IInterface;

begin
  WriteLn('main');
  TProgramSpecial.Touch;
  FirstTouch;
  SecondTouch;
  Locals;
  OutArr[0].Tag := 40;
  OutArr[1].Tag := 41;
  OutArr[2].Tag := 42;
  TakeArr(OutArr);
  A.Tag := 1;
  I1 := TNoisy.Create(2);
  C.Tag := 3;
  D.Tag := 4;
  H.Intf := TNoisy.Create(5);
  H.Inner.Tag := 6;
  O.I0 := TNoisy.Create(7);
  O.M.I1 := TNoisy.Create(8);
  O.M.T1.Tag := 9;
  O.M.I2 := TNoisy.Create(10);
  O.M.T2.Tag := 11;
  Arr[0].I1 := TNoisy.Create(12);
  Arr[0].T1.Tag := 13;
  Arr[1].I1 := TNoisy.Create(14);
  Arr[1].T2.Tag := 15;
  OutArr[1].Tag := 16;
  P.I1 := TNoisy.Create(17);
  P.S := 'kept';
  P.I2 := TNoisy.Create(18);
  PA[0] := TNoisy.Create(19);
  PA[1] := TNoisy.Create(20);
  WriteLn('end of main');
end.

(* Libraries: GlobalOrderFirst GlobalOrderSecond *)

(* Output:
first class constructor
init
init
init
first initialization
init
init
init
init
second initialization
program class constructor
init
init
init
init
init
init
init
init
init
init
init
init
init
main
init
init
init
init
init
locals end
fin 35
fin 36
fin 37
fin 34
destroy 33
fin 32
destroy 31
fin 40
fin 41
fin 42
init
init
init
in TakeArr
end of main
fin 1
destroy 2
fin 3
fin 4
fin 6
destroy 5
outer fin
fin 11
destroy 10
fin 9
destroy 8
destroy 7
fin 0
fin 13
destroy 12
fin 15
fin 0
destroy 14
fin 0
fin 16
fin 0
destroy 18
destroy 17
destroy 19
destroy 20
program class destructor
second finalization
fin 21
fin 25
destroy 24
fin 23
destroy 22
fin 26
first finalization
fin 11
destroy 12
fin 13
fin 14
first class destructor
*)
