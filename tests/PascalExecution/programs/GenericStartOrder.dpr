program GenericStartOrder;
{ Generic types' instances started (their class constructors run) and ended in dcc64's order (TO-DO-PAS "Native Pascal:
  Generic Types' Instances Started in dcc64's Order"): compiling a unit makes its instances, those its source names where
  first named (a type's declaration, an alias declared after a routine, a routine's local variable, an uncalled routine's,
  the block's, a template's type argument, a field's and an ancestor's with their type), then those the bodies of its
  generic routines' and generic types' instances name (the frontend's instances and generic types' methods), each body's
  in the order its instance was made, then those of the bodies these name; the unit that names an instance first in the
  order of initialization starts it, an uncalled routine's naming too (GenericStartsUse); the ends in the reverse order;
  an instance named only by an unused alias or a field of an unused record type never. dcc64 37.0's output, at -O0 and
  -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  GenericStartsGen,
  GenericStartsUse;

type
  TAliasUsed = TR<T3>;
  TAliasUnused = TR<T17>;
  THold = record
    F: TR<T5>;
  end;

  TU = class
    class procedure G<T>; static;
    class procedure G2<T>; static;
    class procedure F<T>(const A: T); static;
    class function Tested<T: class>(O: TObject): Boolean; static;
    class procedure Plain<T>(const A: T); static;
  end;

  TBox<T> = record
    F: TR<T>;
    class procedure Touch; static;
  end;

  TBox2<T> = record
    class procedure Touch; static;
  end;

  TKid<T> = class(TC<T>)
  end;

procedure Unused2;
begin
  TC<T19>.Hello;
end;

procedure P1;
var
  X: TR<T7>;
begin
  X.A[0] := 1;
  WriteLn('P1 ', X.A[0]);
end;

class procedure TU.G<T>;
begin
  TR<T>.Hello;
end;

class procedure TU.G2<T>;
begin
  TC<T>.Hello;
  TU.G<T>;
end;

type
  TLater = TR<T6>;

procedure P2;
begin
  TC<T9>.Hello;
end;

class procedure TU.F<T>(const A: T);
begin
  var X: T := A;
  TC<T>.Hello;
  WriteLn('F ', SizeOf(X));
end;

class function TU.Tested<T>(O: TObject): Boolean;
begin
  Result := O is T;
end;

class procedure TU.Plain<T>(const A: T);
begin
  TR<T31>.Hello;
  WriteLn('Plain ', SizeOf(A));
end;

class procedure TBox<T>.Touch;
begin
  TR<T>.Hello;
end;

class procedure TBox2<T>.Touch;
begin
  TC<T>.Hello;
end;

procedure Unused;
begin
  TC<T10>.Hello;
end;

procedure P5;
begin
  TC<T22>.Hello;
end;

procedure Pa;
begin
  TU.G<T25>;
end;

procedure Pb;
begin
  TU.G2<T26>;
  TKid<T29>.Hello;
end;

var
  H: THold;
  Z: T12;
  Y: T4;
  O: TObject;

begin
  try
    WriteLn('main');
    TR<T4>.Hello;
    P2;
    P1;
    TAliasUsed.Hello;
    TLater.Hello;
    H.F.A[0] := 0;
    TU.G<T11>;
    FillChar(Z, SizeOf(Z), 0);
    TU.F<T12>(Z);
    UseIt;
    TR<T7>.Hello;
    TR<T18>.Hello;
    TBox<T20>.Touch;
    O := TObject.Create;
    WriteLn(TU.Tested<TC<T23>>(O));
    O.Free;
    P5;
    TC<T19>.Hello;
    TR<T21>.Hello;
    TU.G<T27>;
    TBox2<T28>.Touch;
    FillChar(Y, SizeOf(Y), 0);
    TU.Plain<T4>(Y);
    Pb;
    Pa;
    TU.G2<T30>;
    WriteLn('done');
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
R start 13
C start 14
R start 15
R start 21
R start 16
GenericStartsUse init
R hello 16
R start 3
C start 19
R start 7
R start 6
C start 9
R start 31
C start 22
C start 29
R start 4
R start 18
R start 20
C start 23
R start 25
C start 26
R start 11
C start 12
R start 27
C start 28
C start 30
R start 26
R start 30
main
R hello 4
C hello 9
P1 1
R hello 3
R hello 6
R hello 11
C hello 12
F 12
R hello 15
C hello 14
R hello 13
R hello 7
R hello 18
R hello 20
FALSE
C hello 22
C hello 19
R hello 21
R hello 27
C hello 28
R hello 31
Plain 4
C hello 26
R hello 26
C hello 29
R hello 25
C hello 30
R hello 30
done
R end 30
R end 26
C end 30
C end 28
R end 27
C end 12
R end 11
C end 26
R end 25
C end 23
R end 20
R end 18
R end 4
C end 29
C end 22
R end 31
C end 9
R end 6
R end 7
C end 19
R end 3
GenericStartsUse final
R end 16
R end 21
R end 15
C end 14
R end 13
*)
