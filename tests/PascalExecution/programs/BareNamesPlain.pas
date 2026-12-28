unit BareNamesPlain;
{ A non-generic TBox, which BareNames' units name with and without BareNamesGeneric's TBox<T> after it. }

interface

type
  TBox = class
  public
    Value: Integer;
    constructor Create(AValue: Integer);
    function Describe: string; virtual;
  end;

  TBigBox = class(TBox)
  public
    function Describe: string; override;
  end;

implementation

uses
  System.SysUtils;

constructor TBox.Create(AValue: Integer);
begin
  inherited Create;
  Value := AValue;
end;

function TBox.Describe: string;
begin
  Result := 'box ' + IntToStr(Value);
end;

function TBigBox.Describe: string;
begin
  Result := 'big box ' + IntToStr(Value);
end;

end.
