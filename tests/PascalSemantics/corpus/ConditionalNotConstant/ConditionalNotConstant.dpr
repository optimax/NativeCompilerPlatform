program ConditionalNotConstant;

{$APPTYPE CONSOLE}

// A conditional expression (if C then X else Y) is never a constant, as dcc64 37.0 takes it, its condition a constant
// too (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes):
// E2026 where a constant must be (a constant's value, a typed constant's, an array's bound, a case label), its value
// typed as when the condition is not constant (if True then 1 else 2.5 a Double), and no W1012 for a value out of a
// Byte's range in either branch. dcc64's lines. Written for these checks.

const
  K1 = if True then 1 else 2.5;
  K3 = if True then 1 else 2;
  K4 = if True then 'a' else 'b';
  K5: Integer = if True then 1 else 2;

var
  J: Integer;
  B: Boolean;
  S: string;
  W: Byte;
  A: array[0..(if True then 1 else 2)] of Integer;

procedure Q1; begin J := if True then 1 else 2.5; end;
procedure Q2; begin J := if False then 2.5 else 1; end;
procedure Q3; begin J := K1; end;
procedure Q4; begin S := if True then 1 else W; end;
procedure Q5; begin S := if True then W else 1; end;
procedure Q6; begin S := if True then 'a' else 'bc'; end;
procedure Q7; begin W := if B then 1 else 300; end;
procedure Q8; begin W := if True then 1 else 300; end;
procedure Q9; begin W := if False then 1 else 300; end;
procedure Q10; begin W := if True then 300 else 1; end;
procedure Q11; begin J := K3; end;
procedure Q12; begin case J of if True then 1 else 2: ; end; end;

begin
end.
