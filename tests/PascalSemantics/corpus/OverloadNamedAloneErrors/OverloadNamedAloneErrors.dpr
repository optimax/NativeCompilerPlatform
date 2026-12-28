program OverloadNamedAloneErrors;

{ An overloaded method named without parentheses where its first overload found takes parameters (TO-DO-PAS "Native
  Pascal: An Overloaded Routine Named Without Parentheses Where Its First Overload Takes Parameters"): its call takes an
  ancestor's overload without parameters, as dcc64 37.0 does (S := B.Get, B.Show, TB.Create.Free, nothing reported), but
  its procedural value only one of the overloads of the class that declares the first found, not an ancestor's: E2010
  naming 'Procedure of object' or E2009 for the first, assigned or given to a parameter, as dcc64 37.0 reports them. }

{$APPTYPE CONSOLE}

type
  TA = class
    Made: string;
    constructor Create; overload;
    function Get: string; overload;
    procedure Show; overload;
  end;

  TB = class(TA)
    constructor Create(N: Integer); overload;
    function Get(N: Integer): Integer; overload;
    procedure Show(const S: string); overload;
  end;

  TC = class
    function Get(N: Integer): Integer; overload;
    function Get: string; overload;
  end;

  TE = class(TC)
  end;

  TF = class(TC)
    function Get(const S: string; N: Integer): Integer; overload;
  end;

  TGetter = function: string of object;
  TGetI = function(N: Integer): Integer of object;
  TShow = procedure of object;

constructor TA.Create;
begin
end;

function TA.Get: string;
begin
  Result := Made;
end;

procedure TA.Show;
begin
end;

constructor TB.Create(N: Integer);
begin
end;

function TB.Get(N: Integer): Integer;
begin
  Result := N;
end;

procedure TB.Show(const S: string);
begin
end;

function TC.Get(N: Integer): Integer;
begin
  Result := N;
end;

function TC.Get: string;
begin
  Result := '';
end;

function TF.Get(const S: string; N: Integer): Integer;
begin
  Result := N;
end;

procedure TakeGetter(M: TGetter);
begin
end;

procedure TakeGetI(M: TGetI);
begin
end;

var
  B: TB;
  E: TE;
  F: TF;
  M: TGetter;
  MI: TGetI;
  MS: TShow;
  S: string;
begin
  B := TB.Create;
  S := B.Get;
  B.Show;
  TB.Create.Free;
  M := B.Get;
  MI := B.Get;
  MS := B.Show;
  TakeGetter(B.Get);
  TakeGetI(B.Get);
  E := TE.Create;
  M := E.Get;
  MI := E.Get;
  F := TF.Create;
  S := F.Get;
  M := F.Get;
  MI := F.Get;
  TakeGetter(F.Get);
  TakeGetI(F.Get);
end.
