unit UnitGlobalsB;
{ UnitGlobalsAtTheirEnd.dpr's second unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
  5.7, and its question 1): its globals hold a string, an interface and a dynamic array, released when it is finalized,
  after its finalization section. }

interface

uses
  UnitGlobalsA;

type
  TFromB = class(TNoisy);

var
  S: string;
  I: IInterface;
  D: array of Integer;

implementation

initialization
  S := 'held';
  I := TNoisy.Create('B''s object');
  SetLength(D, 3);
  WriteLn('B initialization');

finalization
  WriteLn('B finalization: S = ''', S, '''');
end.
