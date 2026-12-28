program GenericMethodConstraints;

{$APPTYPE CONSOLE}

// A generic method's constraints, declared in its class and not repeated in its implementation, applied in its body as
// dcc64 37.0 applies them (TO-DO-PAS "Native Pascal: A Generic Method's Constraints in Its Implementation as dcc64's"): an
// interface's method called on a T, a class's method and its value given to the class, T.Create, a record's size; in a
// plain class and in a generic one. A constraint repeated in the implementation is dcc64's E2029 (the corpus's
// GenericMethodConstraintErrors).

(* Output:
P1 shown
P2 der der
P3 TDer
P4 4
P5 8
Q1 shown 4
Q2 der 4
Q3 TBase
*)

type
  IShow = interface
    function Show: string;
  end;

  TShow = class(TInterfacedObject, IShow)
    function Show: string;
  end;

  TBase = class
    function Name: string; virtual;
  end;

  TDer = class(TBase)
    function Name: string; override;
  end;

  TPair = record
    A, B: Integer;
  end;

  TPlain = class
    procedure P1<T: IShow>(const X: T);
    procedure P2<T: TBase>(X: T);
    procedure P3<T: class, constructor>;
    procedure P4<T: record>(const X: T);
    function P5<T: record>: Integer;
  end;

  TGen<U> = class
    procedure Q1<T: IShow>(const X: T; Y: U);
    procedure Q2<T: TBase>(X: T; Y: U);
    procedure Q3<T: TBase, constructor>;
  end;

function TShow.Show: string;
begin
  Result := 'shown';
end;

function TBase.Name: string;
begin
  Result := 'base';
end;

function TDer.Name: string;
begin
  Result := 'der';
end;

procedure TPlain.P1<T>(const X: T);
begin
  Writeln('P1 ', X.Show);
end;

procedure TPlain.P2<T>(X: T);
var
  B: TBase;
begin
  B := X;
  Writeln('P2 ', X.Name, ' ', B.Name);
end;

procedure TPlain.P3<T>;
var
  Y: T;
begin
  Y := T.Create;
  Writeln('P3 ', Y.ClassName);
  Y.Free;
end;

procedure TPlain.P4<T>(const X: T);
begin
  Writeln('P4 ', SizeOf(X));
end;

function TPlain.P5<T>: Integer;
begin
  Result := SizeOf(T);
end;

procedure TGen<U>.Q1<T>(const X: T; Y: U);
begin
  Writeln('Q1 ', X.Show, ' ', SizeOf(Y));
end;

procedure TGen<U>.Q2<T>(X: T; Y: U);
begin
  Writeln('Q2 ', X.Name, ' ', SizeOf(Y));
end;

procedure TGen<U>.Q3<T>;
var
  Y: TBase;
begin
  Y := T.Create;
  Writeln('Q3 ', Y.ClassName);
  Y.Free;
end;

var
  P: TPlain;
  S: IShow;
  D: TDer;
  G: TGen<Integer>;
begin
  P := TPlain.Create;
  S := TShow.Create;
  D := TDer.Create;
  P.P1<IShow>(S);
  P.P2<TDer>(D);
  P.P3<TDer>;
  P.P4<Integer>(5);
  Writeln('P5 ', P.P5<TPair>);
  G := TGen<Integer>.Create;
  G.Q1<IShow>(S, 1);
  G.Q2<TBase>(D, 2);
  G.Q3<TBase>;
  G.Free;
  D.Free;
  P.Free;
end.
