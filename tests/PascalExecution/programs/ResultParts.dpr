program ResultParts;

{$APPTYPE CONSOLE}

{ A function's name that begins an assignment's target in its own body is its Result, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: A Field of a Function's Result Written Through Its Name"): a field, a nested field and an element of a
  record result written through it (MakeRec.X := 1), a static array's element, a string's character; a function with
  parameters, a method, a class method, a record method; in a routine nested in the function, the function's name. An
  object's field, a pointer's target named with a dot (MakePtr.X) and a dynamic array's element are written through the
  Result too; MakePtr^.X and the name read call the function, which a counter shows. The output is dcc64's. }

type
  TInner = record
    X, Y: Integer;
  end;

  TRec = record
    X, Y: Integer;
    Inner: TInner;
    A: array[0..2] of Integer;
  end;

  TArr = array[0..2] of Integer;

  TFoo = class
    function GetRec(N: Integer): TRec;
    class function Make: TRec;
  end;

  TPair = record
    Left: Integer;
    function Doubled: TPair;
  end;

  TObj = class
    Field: Integer;
  end;

  PPoint = ^TPoint;
  TPoint = record
    X: Integer;
  end;

function MakeRec: TRec;
begin
  MakeRec.X := 1;
  MakeRec.Y := 2;
  MakeRec.Inner.X := 3;
  MakeRec.Inner.Y := 4;
  MakeRec.A[0] := 5;
  MakeRec.A[2] := 6;
  MakeRec.A[1] := 0;
end;

function MakeRec2(N: Integer): TRec;
begin
  MakeRec2 := Default(TRec);
  MakeRec2.X := N;
  MakeRec2.Inner.Y := N * 2;
end;

function MakeArr(N: Integer): TArr;
begin
  MakeArr[0] := N;
  MakeArr[1] := N + 1;
  MakeArr[2] := N + 2;
end;

function MakeStr: string;
begin
  MakeStr := 'abc';
  MakeStr[2] := 'X';
end;

function TFoo.GetRec(N: Integer): TRec;
begin
  GetRec := Default(TRec);
  GetRec.X := N;
  GetRec.A[1] := N + 10;
end;

class function TFoo.Make: TRec;
begin
  Make := Default(TRec);
  Make.Y := 42;
end;

function TPair.Doubled: TPair;
begin
  Doubled.Left := Left * 2;
end;

function Outer(N: Integer): TRec;

  procedure SetParts;

    procedure Deeper;
    begin
      Outer.Inner.X := N + 100;
    end;

  begin
    Outer.X := N;
    Outer.A[2] := N + 1;
    Deeper;
  end;

begin
  Outer := Default(TRec);
  SetParts;
end;

var
  ObjCalls, PtrCalls, DynCalls: Integer;
  SpareObj: TObj;
  SparePoint, OwnPoint: TPoint;
  SpareDyn: TArray<Integer>;

function MakeObj: TObj;
begin
  Inc(ObjCalls);
  if ObjCalls > 1 then
  begin
    Result := SpareObj;
    Exit;
  end;
  Result := TObj.Create;
  MakeObj.Field := 5;
end;

function MakePtr: PPoint;
begin
  Inc(PtrCalls);
  if PtrCalls > 1 then
  begin
    Result := @SparePoint;
    Exit;
  end;
  Result := @OwnPoint;
  MakePtr^.X := 7;
  MakePtr.X := MakePtr.X + 1;
end;

function MakeDyn: TArray<Integer>;
begin
  Inc(DynCalls);
  if DynCalls > 1 then
  begin
    Result := SpareDyn;
    Exit;
  end;
  SetLength(Result, 2);
  MakeDyn[1] := 9;
end;

var
  R: TRec;
  A: TArr;
  F: TFoo;
  P: TPair;
  O: TObj;
  D: TArray<Integer>;
begin
  R := MakeRec;
  Writeln(R.X, ' ', R.Y, ' ', R.Inner.X, ' ', R.Inner.Y, ' ', R.A[0], ' ', R.A[1], ' ', R.A[2]);
  R := MakeRec2(7);
  Writeln(R.X, ' ', R.Y, ' ', R.Inner.Y);
  A := MakeArr(4);
  Writeln(A[0], ' ', A[1], ' ', A[2]);
  Writeln(MakeStr);
  F := TFoo.Create;
  R := F.GetRec(3);
  Writeln(R.X, ' ', R.A[1], ' ', TFoo.Make.Y);
  F.Free;
  P.Left := 21;
  Writeln(P.Doubled.Left);
  R := Outer(5);
  Writeln(R.X, ' ', R.A[2], ' ', R.Inner.X);
  SpareObj := TObj.Create;
  O := MakeObj;
  Writeln(O.Field, ' ', SpareObj.Field, ' ', ObjCalls);
  O.Free;
  SpareObj.Free;
  MakePtr;
  Writeln(OwnPoint.X, ' ', SparePoint.X, ' ', PtrCalls);
  SetLength(SpareDyn, 2);
  D := MakeDyn;
  Writeln(D[1], ' ', SpareDyn[1], ' ', DynCalls);
end.

(* Output:
1 2 3 4 5 0 6
7 0 14
4 5 6
aXc
3 13 42
42
5 6 105
5 0 1
8 7 3
9 0 1
*)
