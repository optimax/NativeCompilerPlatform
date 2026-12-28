program ConstantRecordTable;
{ The program of npas's check of a static array constant's lowering where a record's field holds it (tests\PascalExecution\
  Program.cs): $init copies its bytes over it at once, by one call of System's _Move (TO-DO-PAS "Native Pascal: Transcendental
  Functions"), where an assignment for each element made LLVM's optimizer take minutes over tables of thousands of words; a
  typed constant of the array alone is a global of its bytes (command-line\ConstantTable). }
type
  TWords = record
    Words: array[0..3] of Word;
  end;
const
  Held: TWords = (Words: (1, 2, 3, 4));
begin
  WriteLn(Held.Words[0] + Held.Words[3]);
end.
