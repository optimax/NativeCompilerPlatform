program RoundTruncOperatorTypes;

{ Round and Trunc of a record's own class operators, as dcc64 37.0 types them (TO-DO-PAS "Native Pascal: Round and Trunc
  of a Record's Own Operator, and of a Variant"): the operator's result, whatever its type (E2010 names it), a call as a
  statement, parenthesized too, where Round and Trunc of a Variant are an Int64 that is no statement (E2014); Round of a
  record of a Trunc operator alone E2015. }

{$APPTYPE CONSOLE}

type
  TRL = record
    X: Double;
    class operator Round(const A: TRL): Int64;
    class operator Trunc(const A: TRL): Int64;
  end;
  TRS = record
    X: Double;
    class operator Round(const A: TRS): string;
  end;
  TRT = record
    X: Double;
    class operator Trunc(const A: TRT): Integer;
  end;
  TRV = record
    X: Double;
    class operator Round(const A: TRV): Variant;
  end;

class operator TRL.Round(const A: TRL): Int64; begin Result := 1; end;
class operator TRL.Trunc(const A: TRL): Int64; begin Result := 2; end;
class operator TRS.Round(const A: TRS): string; begin Result := 'x'; end;
class operator TRT.Trunc(const A: TRT): Integer; begin Result := 3; end;
class operator TRV.Round(const A: TRV): Variant; begin Result := 4; end;

var
  RL: TRL; RS: TRS; RT: TRT; RV: TRV; V: Variant; I: Integer; S: string; D: Double;
begin
  Round(V);
  Trunc(V);
  Round(RL);
  Trunc(RL);
  Round(RS);
  (Round(RL));
  Round(TRL(RL));
  S := Trunc(RL);
  I := Round(RS);
  S := Round(V);
  I := Round(RT);
  I := Trunc(RT);
  S := Trunc(RT);
  D := Round(RV);
  S := Round(RV);
  I := Round(RL) + Trunc(RT);
end.
