program ConstantTable;
{ The program of npas's check of a static array constant's lowering (tests\PascalExecution\Program.cs, TO-DO-PAS "Native
  Pascal: Typed Constants of Numbers as Read-Only Data"): a global of its bytes, which the image holds, nothing copying
  them at the start; command-line\ConstantRecordTable's record copies its array's bytes at once. }
const
  Words: array[0..3] of Word = (1, 2, 3, 4);
begin
  WriteLn(Words[0] + Words[3]);
end.
