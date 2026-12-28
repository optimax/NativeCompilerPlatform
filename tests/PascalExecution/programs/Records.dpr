program Records;
{ Records as values: fields read and written, copied by assignment and by value parameters, var parameters, function
  results, nested records, arrays of records, pointers to records (P^.X and P.X), records with string and dynamic array
  fields (a copy keeps its own), typed constants, class vars, and a packed record and variant parts laid out as Delphi
  lays them out (sizes and offsets), a variant part's fields sharing their bytes. }
type
  TPoint = record
    X, Y: Integer;
  end;

  TRect = record
    TopLeft, BottomRight: TPoint;
  end;

  TPerson = record
    Name: string;
    Age: Byte;
    Tags: array of string;
  end;

  TMixed = record
    A: Byte;
    B: Int64;
    C: Word;
    D: Boolean;
  end;

  TPacked = packed record
    A: Byte;
    B: Integer;
    C: Word;
    D: Double;
  end;

  TShape = record
    Name: string;
    case Kind: Byte of
      0: (Radius: Double);
      1: (Width, Height: Integer);
      2: (Bytes: array[0..7] of Byte);
  end;

  TValue = record
    case Integer of
      0: (I: Integer);
      1: (S: Single);
      2: (Lo, Hi: Word);
  end;

  PPoint = ^TPoint;

  TCounter = record
    class var Count: Integer;
    Value: Integer;
  end;

var
  P, Q: TPoint;
  R: TRect;
  A, B: TPerson;
  Points: array[0..2] of TPoint;
  Dyn: array of TPoint;
  M: TMixed;
  K: TPacked;
  Shape: TShape;
  V: TValue;
  PP: PPoint;
  I: Integer;
  C1, C2: TCounter;

const
  Origin: TPoint = (X: 0; Y: 0);
  Square: TRect = (TopLeft: (X: 1; Y: 2); BottomRight: (X: 3; Y: 4));
  Corners: array[0..1] of TPoint = ((X: 10; Y: 20), (X: 30; Y: 40));

function MakePoint(X, Y: Integer): TPoint;
begin
  Result.X := X;
  Result.Y := Y;
end;

procedure Shift(var Pt: TPoint; DX: Integer);
begin
  Inc(Pt.X, DX);
end;

function Sum(Pt: TPoint): Integer;
begin
  Pt.X := Pt.X * 100;
  Result := Pt.X + Pt.Y;
end;

function Offset(Base, Field: Pointer): NativeInt;
begin
  Result := NativeInt(Field) - NativeInt(Base);
end;

begin
  P.X := 1;
  P.Y := 2;
  Q := P;
  Q.X := 10;
  WriteLn(P.X, ' ', P.Y, ' ', Q.X, ' ', Q.Y);
  R.TopLeft := P;
  R.BottomRight := MakePoint(5, 6);
  WriteLn(R.TopLeft.Y, ' ', R.BottomRight.X, ' ', MakePoint(7, 8).Y);
  Shift(P, 5);
  WriteLn(P.X, ' ', Sum(P), ' ', P.X);
  for I := 0 to 2 do
  begin
    Points[I].X := I;
    Points[I].Y := I * I;
  end;
  SetLength(Dyn, 2);
  Dyn[1] := Points[2];
  Dyn[0].X := 7;
  WriteLn(Points[1].Y, ' ', Points[2].Y, ' ', Dyn[1].Y, ' ', Dyn[0].X, ' ', Length(Dyn));
  PP := @P;
  PP^.Y := 9;
  WriteLn(P.Y, ' ', PP.X);
  A.Name := 'Ann';
  A.Age := 30;
  SetLength(A.Tags, 1);
  A.Tags[0] := 'x';
  B := A;
  B.Name := B.Name + 'a';
  B.Age := 31;
  SetLength(B.Tags, 2);
  B.Tags[1] := 'y';
  WriteLn(A.Name, ' ', A.Age, ' ', Length(A.Tags), ' ', B.Name, ' ', B.Age, ' ', B.Tags[0], B.Tags[1]);
  WriteLn(Origin.X, ' ', Square.BottomRight.Y, ' ', Square.TopLeft.X, ' ', Corners[1].X, ' ', Corners[0].Y);
  WriteLn(SizeOf(TPoint), ' ', SizeOf(TRect), ' ', SizeOf(TMixed), ' ', SizeOf(TPacked), ' ', SizeOf(TShape), ' ', SizeOf(TValue));
  WriteLn(Offset(@M, @M.B), ' ', Offset(@M, @M.C), ' ', Offset(@M, @M.D), ' ', Offset(@K, @K.B), ' ', Offset(@K, @K.D), ' ',
    Offset(@Shape, @Shape.Kind), ' ', Offset(@Shape, @Shape.Radius), ' ', Offset(@Shape, @Shape.Height));
  K.A := 1;
  K.B := 100000;
  K.C := 65535;
  K.D := 2.5;
  WriteLn(K.A, ' ', K.B, ' ', K.C, ' ', K.D:0:2);
  Shape.Name := 'box';
  Shape.Kind := 1;
  Shape.Width := 3;
  Shape.Height := 4;
  WriteLn(Shape.Name, ' ', Shape.Kind, ' ', Shape.Width * Shape.Height, ' ', Shape.Bytes[0], ' ', Shape.Bytes[4]);
  V.I := $00020001;
  WriteLn(V.Lo, ' ', V.Hi);
  V.S := 1.0;
  WriteLn(V.I);
  C1.Value := 1;
  TCounter.Count := 5;
  Inc(C2.Count);
  WriteLn(C1.Count, ' ', TCounter.Count, ' ', C1.Value);
end.

(* Output:
1 2 10 2
2 5 8
6 602 6
1 4 4 7 2
9 6
Ann 30 1 Anna 31 xy
0 4 1 30 20
8 16 24 15 24 4
8 16 18 1 7 8 16 20
1 100000 65535 2.50
box 1 12 3 4
1 2
1065353216
6 6 1
*)
