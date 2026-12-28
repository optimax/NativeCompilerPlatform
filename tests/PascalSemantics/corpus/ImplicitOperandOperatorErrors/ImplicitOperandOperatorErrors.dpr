program ImplicitOperandOperatorErrors;
{ A binary operator beside a record's value where dcc64 37.0 finds no operator through a record's class operator
  Implicit, or two (TO-DO-PAS "Native Pascal: An Operand Converted by a Class Operator Implicit, as dcc64"), its
  diagnostics on dcc64's lines: two operators each taking a string through its own record's Implicit (E2251, whichever is
  declared first); an operator of a record that is neither operand's (E2015), operands no Implicit converts (a Double, a
  Variant to operators from Integer and from string, nil, another record: E2015), and that Variant assigned and given to
  the record (E2010). Written for these checks. }

type
  TTrio = record
    T: string;
    class operator Implicit(const S: string): TTrio;
  end;

  TDuo = record
    S: string;
    class operator Add(const A, B: TDuo): TDuo;
    class operator Add(const A: TDuo; const B: TTrio): TDuo;
    class operator Subtract(const A, B: TDuo): TDuo;
    class operator Implicit(const S: string): TDuo;
  end;

  TLater = record
    S: string;
    class operator Add(const A: TLater; const B: TTrio): TLater;
    class operator Add(const A, B: TLater): TLater;
    class operator Implicit(const S: string): TLater;
  end;

  TQuad = record
    Q: string;
    class operator Implicit(const Q: TQuad): TDuo;
  end;

  TPair = record
    S: string;
    class operator Add(const A, B: TPair): TPair;
    class operator Implicit(I: Integer): TPair;
    class operator Implicit(const S: string): TPair;
  end;

class operator TTrio.Implicit(const S: string): TTrio;
begin
  Result.T := S;
end;

class operator TDuo.Add(const A, B: TDuo): TDuo;
begin
  Result.S := A.S + B.S;
end;

class operator TDuo.Add(const A: TDuo; const B: TTrio): TDuo;
begin
  Result.S := A.S + B.T;
end;

class operator TDuo.Subtract(const A, B: TDuo): TDuo;
begin
  Result.S := A.S + B.S;
end;

class operator TDuo.Implicit(const S: string): TDuo;
begin
  Result.S := S;
end;

class operator TLater.Add(const A: TLater; const B: TTrio): TLater;
begin
  Result.S := A.S + B.T;
end;

class operator TLater.Add(const A, B: TLater): TLater;
begin
  Result.S := A.S + B.S;
end;

class operator TLater.Implicit(const S: string): TLater;
begin
  Result.S := S;
end;

class operator TQuad.Implicit(const Q: TQuad): TDuo;
begin
  Result.S := Q.Q;
end;

class operator TPair.Add(const A, B: TPair): TPair;
begin
  Result.S := A.S + B.S;
end;

class operator TPair.Implicit(I: Integer): TPair;
begin
  Result.S := 'i';
end;

class operator TPair.Implicit(const S: string): TPair;
begin
  Result.S := S;
end;

procedure TakePair(const P: TPair);
begin
end;

var
  D, E: TDuo;
  L: TLater;
  T: TTrio;
  Q: TQuad;
  P: TPair;
  S: string;
  V: Variant;
begin
  E := D + 'w';
  E := D + S;
  L := L + 'w';
  E := 'w' - T;
  E := T - 'w';
  E := Q - Q;
  E := T - T;
  P := P + 1.5;
  P := P + V;
  P := P + nil;
  P := P + D;
  P := V;
  TakePair(V);
  WriteLn(E.S, L.S, P.S);
end.
