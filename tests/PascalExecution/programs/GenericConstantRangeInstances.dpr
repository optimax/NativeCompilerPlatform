program GenericConstantRangeInstances;
{ The generic instances of the anonymous subranges that integer constants and bracketed lists give a type parameter (0..127
  of one byte, 0..32767 of two, 0..2147483647 of four), as dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: One Generic
  Instance for the Anonymous Subranges of Integer Constants"): a generic type's instances of the three share their class
  variables, a class's and a record's, in the unit's code and the program's alike, built from the unit's source and against
  its .nlib alike, while each keeps its own T in a method of T's parameters (SizeOf, the value); a generic routine's
  instances are one for each subrange; a named type's instances (Byte, Word, Cardinal, Integer, ShortInt, a declared
  0..127) are each their own, TBox<Integer> named too. Each call: SizeOf(T), the value, TBox<T>'s count, TRec<T>'s count.
  dcc64's code of the methods of no T's parameter, shared among these instances, is not npas's (the Language Reference's
  section 16, item 34), so none is shown; their names are GenericConstantRangeNames'. }

{$APPTYPE CONSOLE}

uses
  GenericConstantRangeInstancesUnit;

type
  TSmall = 0..127;

  TJar<T> = class
    class var Count: Integer;
  end;

  TProgram = class
    class procedure Local<T>(X: T);
  end;

class procedure TProgram.Local<T>(X: T);
begin
  Inc(TJar<T>.Count);
  Write(' ', SizeOf(T), '#', TJar<T>.Count);
end;

var
  N: Integer;

begin
  UnitMakes;
  Write('program:');
  TUtil.One(5);
  TUtil.One(300);
  TUtil.One(70000);
  TUtil.Elem([6]);
  TUtil.Elem([301, 302]);
  TUtil.Elem([70001]);
  WriteLn;
  Write('named:');
  TUtil.One(200);
  TUtil.One(40000);
  TUtil.One(3000000000);
  TUtil.One(Integer(7));
  TUtil.One(TSmall(8));
  TUtil.One(-1);
  TUtil.One(Byte(9));
  WriteLn;
  Write('explicit:');
  TBox<Integer>.Hit(10);
  TBox<TSmall>.Hit(11);
  TBox<Byte>.Hit(12);
  WriteLn;
  Write('local:');
  TProgram.Local(300);
  TProgram.Local(5);
  for N := 1 to 2 do TProgram.Local(2147483647);
  TProgram.Local(Integer(1));
  TProgram.Local(128);
  WriteLn;
  WriteLn('counts: ', TBox<Integer>.Count, ' ', TBox<TSmall>.Count, ' ', TBox<Byte>.Count, ' ', TRec<Integer>.Count, ' ',
    TJar<Integer>.Count);
end.

(* Libraries: GenericConstantRangeInstancesUnit *)
(* Output:
unit: 4:70000#1/1 1:5#2/2 2:300#3/3
program: 1:5#4/4 2:300#5/5 4:70000#6/6 1:6#7/7 2:301#8/8 4:70001#9/9
named: 1:200#1/1 2:40000#1/1 4:3000000000#1/1 4:7#1/1 1:8#1/1 1:255#1/1 1:9#2/2
explicit: 4:10#2 1:11#2 1:12#3
local: 2#1 1#2 4#3 4#4 4#1 1#1
counts: 2 2 3 1 1
*)
