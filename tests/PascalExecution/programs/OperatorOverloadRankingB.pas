unit OperatorOverloadRankingB;
{ OperatorOverloadRanking's second unit, used after the first: SQ's overloads, which leave out the first unit's SQ, and
  SR, not declared overload, which hides the first unit's. }

interface

procedure SQ(X, Y: Integer); overload;
procedure SQ(X, Y: Double); overload;
procedure SR(X, Y: Integer);

implementation

procedure SQ(X, Y: Integer);
begin
  WriteLn('SQ: B Integer');
end;

procedure SQ(X, Y: Double);
begin
  WriteLn('SQ: B Double');
end;

procedure SR(X, Y: Integer);
begin
  WriteLn('SR: B Integer');
end;

end.
