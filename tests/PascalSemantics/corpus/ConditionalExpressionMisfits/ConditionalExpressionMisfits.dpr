program ConditionalExpressionMisfits;

{$APPTYPE CONSOLE}

// Conditional expressions (if B then X else Y) whose two values do not fit each other, as dcc64 37.0 reports them
// (TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its
// probes): E2010 at the else's value, naming the two values' types, where they are of kinds that do not mix (an integer
// and a character, a string and a number, an enumeration and an integer, a pointer and an object, a Variant and another
// type, a procedure's call and a value), nothing where they do (a real and an integer, a string and a character after
// it, nil and an object). dcc64's lines. Written for these checks.

type
  TE = (eA, eB);

var
  J: Integer;
  B: Boolean;
  S: string;
  C: Char;
  D: Double;
  O: TObject;
  P: Pointer;
  W: Byte;
  E: TE;
  V: Variant;

procedure Q1; begin D := if B then 2.5 else 1; end;
procedure Q2; begin S := if B then 'a' else 'bc'; end;
procedure Q3; begin S := if B then 'ab' else 'c'; end;
procedure Q4; begin J := if B then W else 300; end;
procedure Q5; begin O := if B then nil else O; end;
procedure Q6; begin O := if B then O else nil; end;
procedure Q7; begin J := if B then J else WriteLn(1); end;
procedure Q8; begin J := if B then J else Missing; end;
procedure Q9; begin J := if B then W else J; end;
procedure Q10; begin W := if B then J else W; end;
procedure Q11; begin E := if B then eA else 1; end;
procedure Q12; begin J := if B then 1 else eA; end;
procedure Q13; begin S := if B then S else C; end;
procedure Q14; begin C := if B then C else S; end;
procedure Q15; begin P := if B then P else O; end;
procedure Q16; begin O := if B then O else P; end;
procedure Q17; begin V := if B then V else 1; end;
procedure Q18; begin J := if B then 1 else V; end;
procedure Q19; begin D := if B then J else D; end;
procedure Q20; begin J := if B then 1 else 'a'; J := 'x'; end;
procedure Q21; begin WriteLn(if B then 1 else 'a'); end;
procedure Q22; begin if (if B then 1 else 'a') = 1 then ; end;
procedure Q23; begin J := (if B then 1 else 'a') + 1; end;

begin
end.
