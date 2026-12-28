unit FinalAcrossBase;
{ A unit with a finalization section, which FinalAcrossEnder ends (FinalizationAcross). }

interface

var
  Lines: Integer;

implementation

initialization
  WriteLn('FinalAcrossBase: initialization');
finalization
  WriteLn('FinalAcrossBase: finalization');
end.
