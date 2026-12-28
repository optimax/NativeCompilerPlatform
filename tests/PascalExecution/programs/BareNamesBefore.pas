unit BareNamesBefore;
{ BareNamesGeneric before BareNamesPlain in the uses clause: TBox is the plain one, as it is the nearer. }

interface

uses
  BareNamesGeneric, BareNamesPlain;

function MakeBefore: TBox;
function GenericBefore: string;

implementation

function MakeBefore: TBox;
begin
  Result := TBox.Create(7);
end;

function GenericBefore: string;
var
  Box: TBox<string>;
begin
  Box := TBox<string>.Create('x');
  Result := Box.Describe + ' ' + Box.Item;
  Box.Free;
end;

end.
