program StaticArrayPropertyAddresses;

{ @ of an element of a static array that a property a field reads holds, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
  @ of an Element of a Static Array Property"): the field's element's address, written through too, of an array from 0 or
  from 1, of two indexes, in brackets of their own or not, a record element and its field, and an element of an array
  field of a record property; a dynamic array property's element and the whole property's address as before. dcc64 37.0
  prints the same. }

{$APPTYPE CONSOLE}

type
  TArr = array[0..3] of Integer;
  TArr1 = array[1..3] of Integer;
  TArr2 = array[0..1, 0..1] of Integer;
  TDyn = array of Integer;
  TRec = record
    A: TArr;
  end;
  TPoint2 = record
    X, Y: Integer;
  end;
  TPoints = array[0..1] of TPoint2;
  TC = class
    FSA: TArr;
    FSA1: TArr1;
    FA2: TArr2;
    FDA: TDyn;
    FR: TRec;
    FPS: TPoints;
    FI: Integer;
    function GetDA: TDyn;
    property SA: TArr read FSA;
    property SA1: TArr1 read FSA1;
    property A2: TArr2 read FA2;
    property DA: TDyn read FDA;
    property MDA: TDyn read GetDA;
    property R: TRec read FR;
    property PS: TPoints read FPS;
    property I: Integer read FI;
  end;

function TC.GetDA: TDyn;
begin
  Result := FDA;
end;

var
  C: TC;
  P: PInteger;
  Q: ^TPoint2;

begin
  C := TC.Create;
  C.FSA[0] := 10; C.FSA[1] := 11; C.FSA[2] := 12;
  C.FSA1[1] := 21; C.FSA1[2] := 22;
  C.FA2[1, 0] := 50; C.FA2[1, 1] := 51;
  SetLength(C.FDA, 3);
  C.FDA[0] := 30; C.FDA[1] := 31;
  C.FR.A[2] := 42;
  C.FPS[1].X := 61; C.FPS[1].Y := 62;
  C.FI := 7;
  P := @C.SA[1]; WriteLn(P^, ' ', P = @C.FSA[1]);
  P := @C.SA1[2]; WriteLn(P^, ' ', P = @C.FSA1[2]);
  P := @C.A2[1, 1]; WriteLn(P^, ' ', P = @C.FA2[1, 1]);
  P := @C.A2[1][0]; WriteLn(P^, ' ', P = @C.FA2[1, 0]);
  P := @C.DA[1]; WriteLn(P^, ' ', P = @C.FDA[1]);
  P := @C.MDA[1]; WriteLn(P^, ' ', P = @C.FDA[1]);
  P := @C.R.A[2]; WriteLn(P^, ' ', P = @C.FR.A[2]);
  P^ := 99; WriteLn(C.FR.A[2]);
  P := @C.SA[1]; P^ := 77; WriteLn(C.FSA[1]);
  P := @(C.SA[2]); WriteLn(P^);
  P := @C.SA; WriteLn(P^);
  P := @C.PS[1].Y; WriteLn(P^, ' ', P = @C.FPS[1].Y);
  Q := @C.PS[1]; WriteLn(Q^.X, ' ', Q = @C.FPS[1]);
  Q^.X := 63; WriteLn(C.FPS[1].X);
  P := @C.I; WriteLn(P^, ' ', P = @C.FI);
  C.Free;
end.

(* Output:
11 TRUE
22 TRUE
51 TRUE
50 TRUE
31 TRUE
31 TRUE
42 TRUE
99
77
12
10
62 TRUE
61 TRUE
63
7 TRUE
*)
