program AbsoluteLastDeclaration;

{ A variable declared absolute that ends its section in error, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: The
  Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint Directives, as dcc64"): over a member of
  what has no members (O.R.A.Foo of a Word A, I.Foo of an Integer), E2671 at the member, then "Type expected but 'BEGIN'
  found" at the word after the declaration ('CONST', 'TYPE', 'VAR', 'LABEL', 'RESOURCESTRING', 'THREADVAR' too), nothing
  more where another variable follows; absolute after the variable's hint directive, E1030 at absolute and nothing more,
  its target not bound (Missing, 5), its expression's own error by dcc64's rule for errors close together. }

{$APPTYPE CONSOLE}

type
  TInner = record A: Word; end;
  TOuter = record R: TInner; end;

var
  O: TOuter;
  AR: array[0..1] of TOuter;
  I: Integer;

procedure P1;
var
  X: Integer absolute O.R.A.Foo;
begin
end;

procedure P2;
var
  X: Integer absolute AR[0].R.A.B;
  Y: Integer;
begin
  Y := 1;
  Writeln(Y);
end;

procedure P3;
var
  X: Integer absolute O.R.A.Foo;
const
  K = 1;
begin
  Writeln(K);
end;

procedure P4;
var
  X: Integer absolute I.Foo;
type
  T = Integer;
begin
end;

procedure P5;
var
  X: Integer absolute I.Foo;
var
  Y: Integer;
begin
  Y := 0;
  Writeln(Y);
end;

procedure P6;
var
  X: Integer absolute I.Foo;
label
  L1;
begin
  goto L1;
L1:
end;

procedure P7;
var
  X: Integer absolute I.Foo;
resourcestring
  RS = 'x';
begin
  Writeln(RS);
end;

procedure H1;
var
  X: Integer platform absolute I;
  Y: Integer;
begin
  Y := 0;
  Writeln(Y);
end;

procedure H2;
var
  X: Integer deprecated absolute I;
const
  K = 2;
begin
  Writeln(K);
end;

procedure H3;
var
  X: Integer platform absolute Missing;
begin
end;

procedure H4;
var
  X: Integer platform absolute 5;
begin
end;

procedure H5;
var
  X: Integer deprecated 'old' absolute I;
begin
end;

procedure H6;
var
  X: Integer platform absolute I + ;
begin
end;

var
  Z: Integer absolute I.Foo;
threadvar
  T: Integer;

begin
  T := 1;
  Writeln(T);
end.
