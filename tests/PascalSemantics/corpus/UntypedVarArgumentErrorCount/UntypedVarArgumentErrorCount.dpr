program UntypedVarArgumentErrorCount;

{$APPTYPE CONSOLE}

// A constant given to an untyped var parameter's argument (E2197), then J := 'x' (E2010), in each of 40 routines, as
// dcc64 37.0 counts them toward its limit of errors (TO-DO-PAS "Native Pascal: A Statement After a Call Ended at a
// Semicolon, and Item 38's Older Cases, as dcc64", its probes): E2197 two errors, the E2010 one, E2226 where the count
// passes 100. dcc64's lines. Written for these checks.

var
  J: Integer;

procedure V(var X: Integer); begin end;
procedure U(var X); begin end;

procedure Q1; begin
  U(1);
  J := 'x';
end;
procedure Q2; begin
  U(1);
  J := 'x';
end;
procedure Q3; begin
  U(1);
  J := 'x';
end;
procedure Q4; begin
  U(1);
  J := 'x';
end;
procedure Q5; begin
  U(1);
  J := 'x';
end;
procedure Q6; begin
  U(1);
  J := 'x';
end;
procedure Q7; begin
  U(1);
  J := 'x';
end;
procedure Q8; begin
  U(1);
  J := 'x';
end;
procedure Q9; begin
  U(1);
  J := 'x';
end;
procedure Q10; begin
  U(1);
  J := 'x';
end;
procedure Q11; begin
  U(1);
  J := 'x';
end;
procedure Q12; begin
  U(1);
  J := 'x';
end;
procedure Q13; begin
  U(1);
  J := 'x';
end;
procedure Q14; begin
  U(1);
  J := 'x';
end;
procedure Q15; begin
  U(1);
  J := 'x';
end;
procedure Q16; begin
  U(1);
  J := 'x';
end;
procedure Q17; begin
  U(1);
  J := 'x';
end;
procedure Q18; begin
  U(1);
  J := 'x';
end;
procedure Q19; begin
  U(1);
  J := 'x';
end;
procedure Q20; begin
  U(1);
  J := 'x';
end;
procedure Q21; begin
  U(1);
  J := 'x';
end;
procedure Q22; begin
  U(1);
  J := 'x';
end;
procedure Q23; begin
  U(1);
  J := 'x';
end;
procedure Q24; begin
  U(1);
  J := 'x';
end;
procedure Q25; begin
  U(1);
  J := 'x';
end;
procedure Q26; begin
  U(1);
  J := 'x';
end;
procedure Q27; begin
  U(1);
  J := 'x';
end;
procedure Q28; begin
  U(1);
  J := 'x';
end;
procedure Q29; begin
  U(1);
  J := 'x';
end;
procedure Q30; begin
  U(1);
  J := 'x';
end;
procedure Q31; begin
  U(1);
  J := 'x';
end;
procedure Q32; begin
  U(1);
  J := 'x';
end;
procedure Q33; begin
  U(1);
  J := 'x';
end;
procedure Q34; begin
  U(1);
  J := 'x';
end;
procedure Q35; begin
  U(1);
  J := 'x';
end;
procedure Q36; begin
  U(1);
  J := 'x';
end;
procedure Q37; begin
  U(1);
  J := 'x';
end;
procedure Q38; begin
  U(1);
  J := 'x';
end;
procedure Q39; begin
  U(1);
  J := 'x';
end;
procedure Q40; begin
  U(1);
  J := 'x';
end;

begin
end.
