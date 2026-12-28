program DefaultForSeveral;

{ E2237 for a default value given to several parameters at once, at the last one's name, before E2239, in each heading,
  as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2237 for Several Names With One Default"). }

{$APPTYPE CONSOLE}

type
  TBox = class
    procedure M(const X, Y: string = 'm');
  end;

procedure P(A, B, C: Integer = 0);
begin
end;

procedure Q(X: Integer; const S, T: string = 'x');
begin
end;

procedure R(var A, B: Integer = 0);
begin
end;

procedure V(var A: Integer = 0);
begin
end;

procedure W(A: Integer; B: Integer = 1);
begin
end;

procedure TBox.M(const X, Y: string = 'm');
begin
end;

begin
end.
