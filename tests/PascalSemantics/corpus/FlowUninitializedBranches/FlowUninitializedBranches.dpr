program FlowUninitializedBranches;

{ W1036 of a variable read where a branch, a loop or a case may have left it without
  a value; W1037 of a for loop's variable read after its loop.
  (TO-DO-PAS "Native Pascal: W1036 for a Variable That Might Not Have Been Initialized", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

type
  TEnum = (eA, eB);
  TRec = record A, B: Integer; end;
  TSet = set of TEnum;
  TArr = array[0..1] of Integer;
  TProc = procedure;
  TMeth = procedure of object;
  TFoo = class procedure M; end;

procedure TFoo.M; begin end;

procedure Types;
var
  I: Integer; I64: Int64; C: Char; Bo: Boolean;
  E: TEnum; D: Double; Cu: Currency;
  Pt: Pointer; O: TObject; Cls: TClass;
  R: TRec; St: TSet; A: TArr; Pr: TProc; Me: TMeth;
  S: ShortString;
begin
  WriteLn(I, I64, C, Bo, Ord(E), D, Cu);
  WriteLn(Pt <> nil, O <> nil, Cls <> nil);
  WriteLn(R.A, eA in St, A[0], Assigned(Pr), Assigned(Me));
  WriteLn(S);
end;

procedure Branches(X: Integer);
var
  A, B, C, D: Integer;
begin
  if X > 0 then A := 1;
  WriteLn(A);
  if X > 0 then B := 1 else B := 2;
  WriteLn(B);
  case X of
    1: C := 1;
    2: C := 2;
  end;
  WriteLn(C);
  while X > 0 do begin D := X; Dec(X); end;
  WriteLn(D);
end;

procedure Loops;
var
  I, J: Integer;
begin
  for I := 1 to 3 do WriteLn(I);
  WriteLn(I);
  for J := 1 to 3 do if J = 2 then Break;
  WriteLn(J);
end;

procedure Twice;
var
  K: Integer;
begin
  WriteLn(K);
  WriteLn(K);
end;

procedure ByVar(var X: Integer); begin X := 1; end;
procedure ByOut(out X: Integer); begin X := 1; end;
procedure ByConst(const X: Integer); begin WriteLn(X); end;

procedure Passed;
var
  A, B, C, D: Integer;
begin
  ByVar(A);
  ByOut(B);
  ByConst(C);
  WriteLn(A, B);
  Inc(D);
end;

var
  G1, G2: Integer;

begin
  Types; Branches(1); Loops; Twice; Passed;
  WriteLn(G1);
  G2 := G2 + 1;
  WriteLn(G2);
end.
