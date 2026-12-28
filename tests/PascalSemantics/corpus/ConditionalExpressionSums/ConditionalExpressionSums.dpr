program ConditionalExpressionSums;

{$APPTYPE CONSOLE}

// A conditional expression (if B then X else Y) of two integers of other types, of the type their sum has, with the
// sum's warnings at the false value, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: What Section 16, Items 38
// and 50 Still List After an Error, as dcc64", its probes): a Byte beside an Integer an Integer, an Integer beside a
// Cardinal an Int64 after W1024, a UInt64 beside an Integer an Int64 after W1073; of one type the type itself (a Byte, a
// Cardinal, a Single, a Currency, a Comp, a Double); reals beside each other a Double, but a Currency beside a Comp a
// Comp. dcc64's lines. Written for these checks.

var
  B: Boolean;
  D: Double;
  Sg: Single;
  Cu: Currency;
  Co: Comp;
  S: string;
  W: Byte;
  Sm: SmallInt;
  J: Integer;
  Ca: Cardinal;
  I64: Int64;
  U64: UInt64;
  Wd: Word;

procedure Q1; begin S := if B then Sg else Sg; end;
procedure Q2; begin S := if B then Cu else Cu; end;
procedure Q3; begin S := if B then Co else Co; end;
procedure Q4; begin S := if B then W else W; end;
procedure Q5; begin S := if B then W else J; end;
procedure Q6; begin S := if B then J else W; end;
procedure Q7; begin S := if B then W else Sm; end;
procedure Q8; begin S := if B then J else Ca; end;
procedure Q9; begin S := if B then Ca else J; end;
procedure Q10; begin S := if B then J else I64; end;
procedure Q11; begin S := if B then U64 else J; end;
procedure Q12; begin S := if B then W else Wd; end;
procedure Q13; begin S := if B then 1 else W; end;
procedure Q14; begin S := if B then W else 1; end;
procedure Q15; begin S := if B then Wd else Sm; end;
procedure Q16; begin S := if B then Cu else Sg; end;
procedure Q17; begin S := if B then Sg else Cu; end;
procedure Q18; begin S := if B then Cu else Co; end;
procedure Q19; begin S := if B then I64 else U64; end;
procedure Q20; begin S := if B then 300 else W; end;
procedure Q21; begin S := if B then Ca else Ca; end;
procedure Q22; begin S := if B then D else D; end;
procedure Q23; begin S := if B then J
  else Ca; end;
procedure Q24; begin S := if B then U64
  else J; end;

begin
end.
