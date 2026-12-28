unit OperatorOverloadRankingA;
{ OperatorOverloadRanking's first unit: SQ, not declared overload, which the second unit's overloads leave out, and SR,
  declared overload, which the second unit's SR, not declared so, hides. }

interface

procedure SQ(X, Y: SmallInt);
procedure SR(X, Y: SmallInt); overload;

implementation

procedure SQ(X, Y: SmallInt);
begin
  WriteLn('SQ: A SmallInt');
end;

procedure SR(X, Y: SmallInt);
begin
  WriteLn('SR: A SmallInt');
end;

end.
