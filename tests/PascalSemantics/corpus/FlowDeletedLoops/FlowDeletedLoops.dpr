program FlowDeletedLoops;

{ A variable named only in a loop dcc64 deletes (a for loop of constant bounds that runs no time, its bounds cut to
  its variable's size, but not one cut so under $R+; while False) is H2164, after the loop's H2135, as dcc64 37.0
  gives both.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

procedure Z1; var I: Integer; begin for I := 1 to 0 do WriteLn(I); end;
procedure Z2; var I, J: Integer; begin J := 0; while False do begin I := 1; J := I; end; WriteLn(J); end;
procedure Z3; var B: Byte; begin for B := 1 to 256 do WriteLn(B); end;
procedure Z4; var I: Integer; begin I := 5; for I := 3 downto 4 do WriteLn(I); WriteLn(I); end;
procedure Z5; var I: Integer; begin I := 5; for I := 1 to 0 do ; end;
procedure Z6; var I, K: Integer; begin K := 0; for I := 10 to 1 do K := K + I; WriteLn(K); end;

{$R+}
procedure Z7; var B: Byte; begin for B := 1 to 256 do WriteLn(B); end;
procedure Z8; var I: Integer; begin for I := 1 to 0 do WriteLn(I); end;
procedure Z9; var B: Byte; begin for B := 300 to 1 do WriteLn(B); end;
{$R-}

procedure Z10; var B: Byte; begin for B := 300 to 1 do WriteLn(B); end;

begin
  Z1; Z2; Z3; Z4; Z5; Z6; Z7; Z8; Z9; Z10;
end.
