program GenericMethodConstraintErrors;

{$APPTYPE CONSOLE}

// A generic method's implementation that repeats a constraint, names its type parameters otherwise or is missing, as
// dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Generic Method's Constraints in Its Implementation as dcc64's"): E2029
// at each constraint's colon, the constraint not read and the declaration's applied in the body; E2037 and E2065 naming
// the method with its declaration's type parameters. dcc64's lines. Written for these checks.

type
  IShow = interface
    function Show: string;
  end;

  IMore = interface
  end;

  TBase = class(TInterfacedObject)
    function Name: string;
  end;

  TPlain = class
    procedure P1<T: TBase>(X: T);
    procedure P2<T: class>(X: T);
    procedure P3<T: record>(X: T);
    procedure P4<T: TBase>(X: T);
    procedure P5<T: TBase; U>(X: T; Y: U);
    procedure P6<T: TBase; U: IShow>(X: T; Y: U);
    procedure P7<T: TBase>(X: T);
    procedure P8<T: TBase>(X: T);
    procedure P9<T: TBase>(X: T);
    procedure Q1<T: TBase>(X: T);
    procedure Q2<T>(X: T);
    procedure A<T>(X: T);
    procedure B<T: class>(X: T);
    procedure C<T: record>(X: T);
    procedure D<T: constructor>(X: T);
    procedure E<T: class, constructor>(X: T);
    procedure F<T: TBase, IShow, IMore>(X: T);
    procedure G<T; U: IShow>(X: T; Y: U);
    procedure H<T, U: IShow>(X: T; Y: U);
    procedure I<T: IShow; U: TBase>(X: T; Y: U);
    function J<T>(X: T): T;
  end;

function TBase.Name: string;
begin
  Result := 'base';
end;

procedure TPlain.P1<T: TBase>(X: T);
var
  I: Integer;
begin
  I := 'a';
  Writeln(X.Name);
  Missing1;
end;

procedure TPlain.P2<T: class>(X: T);
begin
  Missing2;
end;

procedure TPlain.P3<T: record>(X: T);
begin
  Missing3;
end;

procedure TPlain.P4<T: IShow>(X: T);
begin
  Writeln(X.Name);
end;

procedure TPlain.P5<T: TBase; U>(X: T; Y: U);
begin
  Writeln(X.Name);
end;

procedure TPlain.P6<T: TBase;                  U: IShow>(X: T; Y: U);
begin
  Writeln(X.Name, Y.Show);
  Missing6;
end;

procedure TPlain.P7<T:TBase>(X: T);
begin
  Missing7;
end;

procedure TPlain.P8<T: Missing>(X: T);
begin
  Writeln(X.Name);
end;

procedure TPlain.P9<T>(X: T);
var
  B: TBase;
begin
  B := X;
  Writeln(B.Name);
end;

procedure TPlain.Q1<U>(X: U);
begin
  Writeln(X.Name);
end;

procedure TPlain.Q2<U>(X: U);
begin
end;

begin
end.
