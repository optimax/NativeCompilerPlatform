program AnonymousCaptureOrder;

{ E2555 as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2555 Only in the First Anonymous Method That Has One"): at
  each name it reads in an anonymous method begun before any error, among that method's other errors in their order (an
  E2003 between two); not in a nested anonymous method begun after an error, nor in the rest of the method after it, nor
  in any anonymous method begun after an error, a routine's or an argument's, whose other errors are reported. Written for
  these checks. }

type
  TProc = reference to procedure;

procedure Run(const A, B: TProc);
begin
end;

procedure First(var V: Integer; out O: Integer);
var
  P, Inner: TProc;
begin
  P := procedure
    begin
      V := 1;
      Undeclared1 := 1;
      O := 2;
      Inner := procedure
        begin
          V := 3;
        end;
      O := 4;
    end;
end;

procedure Second(var W: Integer);
var
  P: TProc;
begin
  P := procedure
    begin
      W := 1;
      Undeclared2 := 1;
    end;
end;

procedure Arguments(var V: Integer);
begin
  Run(procedure begin V := 1 end, procedure begin Undeclared3 := V end);
end;

begin
end.
