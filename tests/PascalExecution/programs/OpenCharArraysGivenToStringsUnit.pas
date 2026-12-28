unit OpenCharArraysGivenToStringsUnit;
{ OpenCharArraysGivenToStrings' unit: a method's open arrays of characters given to strings. }

interface

type
  TShower = class
    Text: string;
    procedure Show(const A: array of Char; const AA: array of AnsiChar);
  end;

implementation

procedure TShower.Show(const A: array of Char; const AA: array of AnsiChar);
var
  AnS: AnsiString;
begin
  Text := A;
  AnS := AA;
  Text := Text + '/' + string(AnS) + '/' + string(AA) + '/' + AnsiString(A);
  WriteLn(A, ' ', AA);
end;

end.
