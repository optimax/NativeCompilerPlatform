unit TypecastVarArgumentsUnit;
{ A unit's routine that gives typecasts of its locals to var parameters (TypecastVarArguments). }

interface

function UnitTypecastArguments: string;

implementation

procedure Make(var O: TObject);
begin
  O := TObject.Create;
end;

procedure Fill(var B: Byte);
begin
  B := 255;
end;

function UnitTypecastArguments: string;
var
  P: Pointer;
  C: AnsiChar;
  S: string[3];
begin
  Make(TObject(P));
  Result := TObject(P).ClassName;
  TObject(P).Free;
  Fill(Byte(C));
  Str(Ord(C), S);
  Result := Result + ' ' + string(S);
end;

end.
