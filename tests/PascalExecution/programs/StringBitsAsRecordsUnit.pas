unit StringBitsAsRecordsUnit;
{ A unit's routine that reads a string's bits as a record and back (StringBitsAsRecords). }

interface

function UnitBits(const S: string): string;

implementation

type
  TPtrRec = record
    P: Pointer;
  end;

function UnitBits(const S: string): string;
var
  R: TPtrRec;
  N: Integer;
begin
  R := TPtrRec(S);
  N := Length(string(R));
  Result := string(R);
  if R.P = Pointer(S) then Result := Result + ' ' + Chr(Ord('0') + N);
end;

end.
