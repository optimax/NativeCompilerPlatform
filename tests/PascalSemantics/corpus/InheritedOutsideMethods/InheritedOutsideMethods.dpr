program InheritedOutsideMethods;

{$APPTYPE CONSOLE}

// E2075 for inherited, bare or naming a method, in a routine that is no method and in the main block, as dcc64 37.0
// reports it; none in a routine nested in a method, nor in a record's or a class helper's method.

type
  TA = class
    procedure M; virtual;
  end;
  TB = class(TA)
    procedure M; override;
  end;
  TR = record
    procedure M;
  end;
  TH = class helper for TA
    procedure HM;
  end;

procedure TA.M;
begin
end;

procedure TB.M;
  procedure Nested;
    procedure Deeper;
    begin
      inherited;
    end;
  begin
    inherited;
    inherited M;
    Deeper;
  end;
begin
  inherited;
  Nested;
end;

procedure TR.M;
begin
  inherited;
end;

procedure TH.HM;
begin
  inherited;
end;

procedure P;
var
  I: Integer;
begin
  inherited;
  I := 'a';
end;

procedure Q;
begin
  inherited M;
end;

function F: Integer;
begin
  inherited;
  Result := 0;
end;

procedure S;
var
  X: Integer;
begin
  WriteLn(1); inherited; WriteLn(2);
  X := inherited;
  if inherited then
    WriteLn(X);
end;

var
  J: Integer;

begin
  inherited;
  J := 'b';
  inherited M;
end.
