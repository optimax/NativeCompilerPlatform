program ConditionalExpressionTypes;

{$APPTYPE CONSOLE}

// The type of a conditional expression (if B then X else Y), as dcc64 37.0 names it in E2010 (TO-DO-PAS "Native Pascal:
// What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes): of two numbers of other types, or
// of one type where either is an untyped constant, the type their sum has (an integer and a real a Double, a Single
// beside a Double a Double, a Currency beside a number a Comp, an Extended beside an Extended an Extended, an alias the
// type it names); of a character constant before a string the string; else the true value's (an Int64 before 1 an
// Int64, which an Integer takes; a subrange; a TInt = type Integer). dcc64's lines. Written for these checks.

type
  TSub = 1..10;
  TInt = type Integer;
  TDbl = Double;

var
  J: Integer;
  B: Boolean;
  D: Double;
  E: Extended;
  Sg: Single;
  Cu: Currency;
  Co: Comp;
  S: string;
  C: Char;
  W: Byte;
  I64: Int64;
  Sb: TSub;
  Ti: TInt;
  Td: TDbl;

procedure Q1; begin J := if B then 1 else 2.5; end;
procedure Q2; begin J := if B then 2.5 else 1; end;
procedure Q3; begin J := if B then D else 1; end;
procedure Q4; begin C := if B then 'a' else 'bc'; end;
procedure Q5; begin W := if B then J else W; end;
procedure Q6; begin S := if B then 1 else 2.5; end;
procedure Q7; begin J := if B then I64 else 1; end;
procedure Q8; begin J := if B then 1 else I64; end;
procedure Q9; begin WriteLn(if B then 1 else 2.5); end;
procedure Q10; begin J := (if B then 1 else 2.5) + 1; end;
procedure Q11; begin J := if B then 1 else D; end;
procedure Q12; begin J := if B then Sg else 1; end;
procedure Q13; begin J := if B then Sg else D; end;
procedure Q14; begin J := if B then Cu else 1; end;
procedure Q15; begin J := if B then 1 else Cu; end;
procedure Q16; begin J := if B then Co else 1; end;
procedure Q17; begin J := if B then E else 1; end;
procedure Q18; begin J := if B then Cu else D; end;
procedure Q19; begin S := if B then Co else 1; end;
procedure Q20; begin J := if B then 2.5 else Sg; end;
procedure Q21; begin S := if B then 1 else 2; end;
procedure Q22; begin S := if B then J else 2.5; end;
procedure Q23; begin J := if B then 2.5 else 1.5; end;
procedure Q24; begin J := if B then E else E; end;
procedure Q25; begin J := if B then E else D; end;
procedure Q26; begin S := if B then Sb else Sb; end;
procedure Q27; begin S := if B then Sb else J; end;
procedure Q28; begin S := if B then Ti else J; end;
procedure Q29; begin S := if B then Ti else Ti; end;
procedure Q30; begin J := if B then Td else D; end;
procedure Q31; begin S := if B then 300 else 2; end;
procedure Q32; begin J := if B then 'a' else 'bc'; end;
procedure Q33; begin J := if B then Sb else 1; end;

begin
end.
