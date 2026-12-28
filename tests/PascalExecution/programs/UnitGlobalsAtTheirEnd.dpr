program UnitGlobalsAtTheirEnd;
{ A unit's globals finalized with it ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
  5.7, and its question 1, answered (a)), as dcc64 37.0 finalizes them: each unit's after its finalization section, unit
  by unit in the reverse order of their start, so that a unit finalized later finds them released. UnitGlobalsA and
  UnitGlobalsB use each other; a class's reference exists before any unit starts. }

{$APPTYPE CONSOLE}

uses
  UnitGlobalsB;

begin
  WriteLn('main: S = ''', S, '''');
end.

(* Libraries: UnitGlobalsA UnitGlobalsB *)
(* Output:
A initialization, TFromB from TNoisy
B initialization
main: S = 'held'
B finalization: S = 'held'
B's object destroyed
A finalization: B.S = '', B.I assigned FALSE, B.D length 0
*)
