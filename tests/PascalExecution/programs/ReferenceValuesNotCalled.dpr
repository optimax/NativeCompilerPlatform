program ReferenceValuesNotCalled;

// A reference to a routine is called where a name alone reads it, not where it is a pointer's target, an element, or a
// member named through a value (TO-DO-PAS "Native Pascal: A Pointer's Target of a Reference-to Type Not Called"): there
// it is the reference itself, copied, passed, compared with nil and called with its parentheses.

{$APPTYPE CONSOLE}

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRec = record R: TRI; end;
  TBox = class
    FR: TRI;
    property R: TRI read FR;
    function Twice: Integer;
  end;

function TBox.Twice: Integer;
begin
  Result := FR + FR;
end;

procedure TakeR(X: TRI);
begin
  WriteLn('TakeR ', X());
end;

function Pass(X: TRI): TRI;
begin
  Result := X;
end;

var
  Calls: Integer;
  RI, R2: TRI;
  P: PRI;
  Rec: TRec;
  A: array[0..1] of TRI;
  Box: TBox;
  I: Integer;
begin
  RI := function: Integer begin Inc(Calls); Result := 3; end;
  P := @RI;
  R2 := P^;
  WriteLn('copied, calls ', Calls);
  WriteLn(R2());
  TakeR(P^);
  WriteLn(Assigned(P^));
  WriteLn(P^ = nil);
  Rec.R := RI;
  A[0] := Rec.R;
  A[1] := Pass(A[0]);
  WriteLn('stored, calls ', Calls);
  WriteLn(A[1]());
  I := P^() + Rec.R() + A[0]();
  WriteLn(I);
  I := RI + 1;
  WriteLn(I);
  Box := TBox.Create;
  Box.FR := P^;
  R2 := Box.R;
  WriteLn('box, calls ', Calls);
  WriteLn(Box.Twice, ' ', R2());
  Box.Free;
  WriteLn('calls ', Calls);
end.

(* Output:
copied, calls 0
3
TakeR 3
TRUE
FALSE
stored, calls 2
3
9
4
box, calls 7
6 3
calls 10
*)
