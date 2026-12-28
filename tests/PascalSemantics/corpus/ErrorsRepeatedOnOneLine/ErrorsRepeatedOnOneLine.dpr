program ErrorsRepeatedOnOneLine;

{ Errors repeated on one line, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: An Error Repeated on One Line
  Reported Once"): an error at most 10 columns after the last one reported on its line, where dcc64's reading is, is left
  out, whatever its code; one further along is given, the same error again too (two undeclared names, two E2010s, two
  E2008s, duplicate case labels' E2030). Written for these checks. }

var
  I, X: Integer;
  S: string;

procedure P1;
begin
  X := Missing1 + Gone1;
  X := Missing2 +                       Gone2;
  X := 'a'; I := 'b';
  X := 'a';                     I := 'b';
  X := Missing3; Missing4 := 1;
  X := Missing5;                      X := Missing6;
end;

procedure P2;
begin
  case I of
    1: ; 1: ; 1: ;
    2: ;                         2: ;                      2: ;
  end;
end;

procedure P3;
begin
  S := 1; S := 2; S := 3;
  S := 1;                       S := 2;                      S := 3;
  X := 'a' + 1;                 X := 'b' + 1;
end;

procedure P4;
begin
  X := Missing7;
  X := Missing7;                          X := Missing8;
end;

begin
end.
