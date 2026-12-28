program OverloadsNamedAlone;

{ An overloaded routine named without parentheses where its first overload found takes parameters (TO-DO-PAS "Native
  Pascal: An Overloaded Routine Named Without Parentheses Where Its First Overload Takes Parameters"): the call takes the
  overload without parameters, an ancestor's or a used unit's too, as dcc64 takes it. A constructor (TDerived.Create of
  TDerived's Create(N) beside TBase's Create, through a class reference too, TDerived.Create.Free), a method (B.Get,
  B.Show, bare in a method, in a with, inherited Show, a class function), a function and a procedure (G and Q of the
  program's beside the unit's), and a function's procedural value (P := G, the unit's). dcc64's output. }

{$APPTYPE CONSOLE}

uses
  OverloadsNamedAloneBase;

type
  TDerived = class(TBase)
    constructor Create(N: Integer); overload;
    function Get(N: Integer): Integer; overload;
    procedure Show(const S: string); overload;
    class function Make(N: Integer): TBase; overload;
    procedure Run;
  end;

  TDeeper = class(TDerived)
    procedure Report;
  end;

  TDerivedClass = class of TDerived;

  TOwn = class
    Made: string;
    constructor Create(N: Integer); overload;
    constructor Create; overload;
  end;

  TPlain = function: string;

constructor TDerived.Create(N: Integer);
begin
  Made := 'TDerived.Create(N)';
end;

function TDerived.Get(N: Integer): Integer;
begin
  Result := N;
end;

procedure TDerived.Show(const S: string);
begin
  WriteLn('TDerived.Show(S) ', S);
end;

class function TDerived.Make(N: Integer): TBase;
begin
  Result := Create(N);
end;

procedure TDerived.Run;
var
  S: string;
begin
  Show;
  S := Get;
  WriteLn('Run: ', S);
  WriteLn('Run: ', Get, ' ', Get(7));
end;

procedure TDeeper.Report;
begin
  inherited Show;
  WriteLn('Report: ', inherited Get);
end;

constructor TOwn.Create(N: Integer);
begin
  Made := 'TOwn.Create(N)';
end;

constructor TOwn.Create;
begin
  Made := 'TOwn.Create';
end;

function G(N: Integer): Integer; overload;
begin
  Result := N;
end;

procedure Q(N: Integer); overload;
begin
  WriteLn('Q(N)');
end;

var
  B: TBase;
  D: TDerived;
  C: TDerivedClass;
  O: TOwn;
  S: string;
  P: TPlain;
begin
  D := TDerived.Create;
  WriteLn(D.Made);
  S := D.Get;
  WriteLn(S);
  WriteLn(D.Get, ' ', D.Get(3));
  D.Show;
  D.Show('s');
  with D do
    Show;
  D.Run;
  D.Free;
  TDerived.Create.Free;
  WriteLn(TDerived.Create.Get);
  WriteLn(TDeeper.Create.Made);
  C := TDeeper;
  B := C.Create;
  WriteLn(B.Made, ' ', B.ClassName);
  TDeeper(B).Report;
  B.Free;
  B := TDerived.Make;
  WriteLn(B.Made);
  B.Free;
  B := TDeeper.Make;
  WriteLn(B.Made);
  B.Free;
  O := TOwn.Create;
  WriteLn(O.Made);
  O.Free;
  S := G;
  WriteLn(S);
  WriteLn(G, ' ', G(5));
  Q;
  Q(1);
  P := G;
  WriteLn(P);
end.

(* Output:
TBase.Create
TBase.Get of TBase.Create
TBase.Get of TBase.Create 3
TBase.Show of TBase.Create
TDerived.Show(S) s
TBase.Show of TBase.Create
TBase.Show of TBase.Create
Run: TBase.Get of TBase.Create
Run: TBase.Get of TBase.Create 7
TBase.Get of TBase.Create
TBase.Create
TBase.Create TDeeper
TBase.Show of TBase.Create
Report: TBase.Get of TBase.Create
TBase.Make of TDerived
TBase.Make of TDeeper
TOwn.Create
OverloadsNamedAloneBase.G
OverloadsNamedAloneBase.G 5
OverloadsNamedAloneBase.Q
Q(N)
OverloadsNamedAloneBase.G
*)
