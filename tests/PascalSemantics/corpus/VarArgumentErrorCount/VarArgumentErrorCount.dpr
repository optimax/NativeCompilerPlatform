program VarArgumentErrorCount;

{$APPTYPE CONSOLE}

// A constant given to a var parameter's argument (E2197), then J := 'x' (E2010), in each of 40 routines, as dcc64 37.0
// counts them toward its limit of errors (TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a Semicolon, and
// Item 38's Older Cases, as dcc64", its probes): E2197 three errors, the E2010 one, E2226 where the count passes 100.
// dcc64's lines. Written for these checks.

var
  J: Integer;

procedure V(var X: Integer); begin end;
procedure U(var X); begin end;

procedure Q1; begin
  V(1);
  J := 'x';
end;
procedure Q2; begin
  V(1);
  J := 'x';
end;
procedure Q3; begin
  V(1);
  J := 'x';
end;
procedure Q4; begin
  V(1);
  J := 'x';
end;
procedure Q5; begin
  V(1);
  J := 'x';
end;
procedure Q6; begin
  V(1);
  J := 'x';
end;
procedure Q7; begin
  V(1);
  J := 'x';
end;
procedure Q8; begin
  V(1);
  J := 'x';
end;
procedure Q9; begin
  V(1);
  J := 'x';
end;
procedure Q10; begin
  V(1);
  J := 'x';
end;
procedure Q11; begin
  V(1);
  J := 'x';
end;
procedure Q12; begin
  V(1);
  J := 'x';
end;
procedure Q13; begin
  V(1);
  J := 'x';
end;
procedure Q14; begin
  V(1);
  J := 'x';
end;
procedure Q15; begin
  V(1);
  J := 'x';
end;
procedure Q16; begin
  V(1);
  J := 'x';
end;
procedure Q17; begin
  V(1);
  J := 'x';
end;
procedure Q18; begin
  V(1);
  J := 'x';
end;
procedure Q19; begin
  V(1);
  J := 'x';
end;
procedure Q20; begin
  V(1);
  J := 'x';
end;
procedure Q21; begin
  V(1);
  J := 'x';
end;
procedure Q22; begin
  V(1);
  J := 'x';
end;
procedure Q23; begin
  V(1);
  J := 'x';
end;
procedure Q24; begin
  V(1);
  J := 'x';
end;
procedure Q25; begin
  V(1);
  J := 'x';
end;
procedure Q26; begin
  V(1);
  J := 'x';
end;
procedure Q27; begin
  V(1);
  J := 'x';
end;
procedure Q28; begin
  V(1);
  J := 'x';
end;
procedure Q29; begin
  V(1);
  J := 'x';
end;
procedure Q30; begin
  V(1);
  J := 'x';
end;
procedure Q31; begin
  V(1);
  J := 'x';
end;
procedure Q32; begin
  V(1);
  J := 'x';
end;
procedure Q33; begin
  V(1);
  J := 'x';
end;
procedure Q34; begin
  V(1);
  J := 'x';
end;
procedure Q35; begin
  V(1);
  J := 'x';
end;
procedure Q36; begin
  V(1);
  J := 'x';
end;
procedure Q37; begin
  V(1);
  J := 'x';
end;
procedure Q38; begin
  V(1);
  J := 'x';
end;
procedure Q39; begin
  V(1);
  J := 'x';
end;
procedure Q40; begin
  V(1);
  J := 'x';
end;

begin
end.
