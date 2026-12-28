program MethodKeptAfterE2252;

{$APPTYPE CONSOLE}

// A call of a method declared twice with identical parameters (E2252) as dcc64 37.0 binds it: to the one it kept where
// the earlier is not overload (M, F, B, D; the record's and the interface's M), E2251 where the earlier is (A, C, E).

type
  TC = class
    procedure M;
    procedure M;
    function F: Integer;
    function F: Integer;
    procedure A(X: Integer); overload;
    procedure A(X: Integer); overload;
    procedure B(X: Integer);
    procedure B(X: Integer); overload;
    procedure C(X: Integer); overload;
    procedure C(X: Integer);
    procedure D(X: Integer);
    procedure D(X: Integer);
    procedure D(X: Integer);
    procedure E(X: Integer); overload;
    procedure E(X: string); overload;
    procedure E(X: Integer);
    procedure Use;
  end;

  TR = record
    procedure M;
    procedure M;
  end;

  IX = interface
    procedure M;
    procedure M;
  end;

procedure TC.M;
begin
end;

function TC.F: Integer;
begin
  Result := 1;
end;

procedure TC.A(X: Integer);
begin
end;

procedure TC.B(X: Integer);
begin
end;

procedure TC.C(X: Integer);
begin
end;

procedure TC.D(X: Integer);
begin
end;

procedure TC.E(X: Integer);
begin
end;

procedure TC.E(X: string);
begin
end;

procedure TC.Use;
begin
  M;
  M();
  WriteLn(F);
  B(1);
  B('a');
end;

procedure TR.M;
begin
end;

var
  O: TC;
  R: TR;
  I: IX;
  K: Integer;

begin
  O := TC.Create;
  O.M;
  O.M();
  K := O.F;
  O.A(1);
  O.B(1);
  O.C(1);
  O.D(1);
  O.D('b');
  O.E(1);
  O.E('s');
  R.M;
  I.M;
  K := 'c';
end.
