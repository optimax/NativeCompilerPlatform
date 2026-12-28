program UntypedWriteErrors;
{ Write and WriteLn of an untyped parameter's value (TO-DO-PAS "Native Pascal: E2054 for Write of an Untyped Parameter, as
  dcc64"; the Language Reference's section 16, item 228 removed): E2054 at the statement, as dcc64 37.0 reports it, for a var,
  a const and an out one, to Output and to a text file, with a width, beside other values, and in a routine nested in its
  routine; one for a statement of two such values, or of one beside a record; none for a typecast of one or its address.
  Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;

procedure A(var X);
begin
  WriteLn(X);
end;

procedure B(const X);
begin
  Write(X);
end;

procedure C(out X);
begin
  WriteLn('a', X, 'b');
end;

procedure D(var X);
var
  F: Text;
begin
  WriteLn(F, X);
end;

procedure E(const X);

  procedure Inner;
  begin
    WriteLn(X);
  end;

begin
  Inner;
end;

procedure G(var X);
begin
  Write(X:5);
end;

procedure H(var X);
begin
  WriteLn(Output, 1, X);
end;

procedure K(var X; const Y);
var
  R: TRec;
begin
  WriteLn(X, Y);
  WriteLn(R, X);
  Write(Integer(X), string(Y));
  WriteLn(@X <> nil);
  WriteLn;
end;

begin
end.
