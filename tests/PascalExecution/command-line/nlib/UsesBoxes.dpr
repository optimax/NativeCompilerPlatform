program UsesBoxes;
{ Instantiates Boxes.nlib's generic, built against Boxes.nlib without its source. }

uses
  Boxes;

var
  B: TBox<Integer>;

begin
  B := TBox<Integer>.Create;
  B.Value := 1;
  WriteLn(B.Get);
end.
