unit MainBlockCapturesLog;

{ The log of MainBlockCaptures: a custom managed record whose Initialize, Finalize and Assign note a serial number, an
  interfaced object that notes when it is made and destroyed; written out by Show, the last time by this unit's
  finalization, after every other unit's globals are finalized. }

interface

uses
  System.SysUtils;

type
  TR = record
    V: Integer;
    class operator Initialize(out Dest: TR);
    class operator Finalize(var Dest: TR);
    class operator Assign(var Dest: TR; const [ref] Src: TR);
  end;

  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

procedure Note(const S: string);
procedure Show(const Title: string);
function MakeR(N: Integer): TR;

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

class operator TR.Assign(var Dest: TR; const [ref] Src: TR);
begin
  Note('A' + IntToStr(Dest.V) + '<' + IntToStr(Src.V));
  Dest.V := Src.V;
end;

function MakeR(N: Integer): TR;
begin
  Note('MakeR' + IntToStr(N) + ':' + IntToStr(Result.V));
  Result.V := Result.V + N;
end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
  Note('create ' + Name);
end;

destructor TNoisy.Destroy;
begin
  Note('destroy ' + Name);
  inherited;
end;

initialization

finalization
  Show('last');
end.
