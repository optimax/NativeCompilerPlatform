unit UnnamedManagedGlobalsLog;

{ The log of UnnamedManagedGlobals: a custom managed record whose Initialize and Finalize note a serial number, a record
  and a static array holding it; written out by Show, the last time by this unit's finalization, after the other units'
  and the program's globals are finalized. }

interface

uses
  System.SysUtils;

type
  TR = record
    V: Integer;
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
  end;

  THolder = record
    Tag: Integer;
    R: TR;
  end;

  TArr = array[0..1] of TR;

procedure Note(const S: string);
procedure Show(const Title: string);

implementation

var
  Serial: Integer;
  Log: string;

procedure Note(const S: string);
begin
  if Log <> '' then
    Log := Log + ' ';
  Log := Log + S;
end;

procedure Show(const Title: string);
begin
  WriteLn(Title, ': ', Log);
  Log := '';
end;

class operator TR.Initialize(out Dest: TR);
begin
  Inc(Serial);
  Dest.V := Serial * 10;
  Note('I' + IntToStr(Dest.V));
end;

class operator TR.Finalize(var Dest: TR);
begin
  Note('F' + IntToStr(Dest.V));
end;

initialization

finalization
  Show('finalization');
end.
