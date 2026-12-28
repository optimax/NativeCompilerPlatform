program VariantDateEnds;

{ Dates at the ends of their range, as dcc64 37.0 writes them (TO-DO-PAS "Native Pascal: Dates' Text at the Ends of Their
  Range as dcc64's"): a date variant's text writes a year before 1000 with its digits alone (1/1/100), where DateToStr
  writes four (1/1/0100); DecodeDate, DateTimeToStr and FormatDateTime take a date from the year 10000 on (1/1/10000),
  its day's number held in an Integer and its year's low 16 bits, zeros before the year 1; DayOfWeek's day the same. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Dated(const Title: string; D: TDateTime);
var
  V: Variant;
  S: string;
  Y, M, Dd: Word;
begin
  Write(Title, ' [', FloatToStr(D), ']');
  try Write(' DTS=', DateTimeToStr(D)); except on E: Exception do Write(' DTS ', E.ClassName, ': ', E.Message); end;
  try Write(' DS=', DateToStr(D)); except on E: Exception do Write(' DS ', E.ClassName, ': ', E.Message); end;
  try Write(' F=', FormatDateTime('yyyy-mm-dd hh:nn:ss "yy="yy "c="c', D)); except on E: Exception do Write(' F ', E.ClassName, ': ', E.Message); end;
  DecodeDate(D, Y, M, Dd);
  Write(' Dec=', Y, '/', M, '/', Dd, ' DOW=', DayOfWeek(D));
  V := VarFromDateTime(D);
  try
    S := V;
    Write(' V=', S, ' | ', V, ' | ', Format('%s', [V]));
  except
    on E: Exception do Write(' V ', E.ClassName, ': ', E.Message);
  end;
  WriteLn;
end;

procedure Decoded(D: TDateTime);
var
  Y, M, Dd, W: Word;
  L: Boolean;
begin
  L := DecodeDateFully(D, Y, M, Dd, W);
  WriteLn('[', FloatToStr(D), '] Dec=', Y, '/', M, '/', Dd, ' dow=', W, ' leap=', L, ' DTS=', DateTimeToStr(D), ' DOW=', DayOfWeek(D));
end;

begin
  Dated('y100', EncodeDate(100, 1, 1));
  Dated('y100 noon', EncodeDate(100, 1, 2) + 0.5);
  Dated('y100 before', EncodeDate(100, 1, 1) - 0.5);
  Dated('y99', EncodeDate(99, 12, 31));
  Dated('y101', EncodeDate(101, 3, 4));
  Dated('y999', EncodeDate(999, 12, 31));
  Dated('y999 to 1000', EncodeDate(999, 12, 31) + 0.75);
  Dated('y1000', EncodeDate(1000, 1, 1));
  Dated('y1', EncodeDate(1, 1, 1));
  Dated('y1899', EncodeDate(1899, 12, 30));
  Dated('y9999', EncodeDate(9999, 12, 31));
  Dated('y9999 late', EncodeDate(9999, 12, 31) + 0.999999);
  Dated('y10000', 2958466);
  Dated('y10000 noon', 2958466.5);
  Dated('y10000 end', 2958831);
  Dated('3000000', 3000000);
  Dated('before y1', -693594);
  Decoded(2958466);
  Decoded(3652059);
  Decoded(23242000);
  Decoded(23242400);
  Decoded(1e8);
  Decoded(1e9);
  Decoded(2147483647);
  Decoded(1e10);
  Decoded(1e11);
  Decoded(-693593);
  Decoded(-693593.5);
  Decoded(-693594);
  Decoded(-1e9);
end.

(* Output:
y100 [-657434] DTS=1/1/0100 DS=1/1/0100 F=0100-01-01 00:00:00 yy=00 c=1/1/0100 Dec=100/1/1 DOW=6 V=1/1/100 | 1/1/100 | 1/1/100
y100 noon [-657432.5] DTS=1/3/0100 12:00:00 PM DS=1/3/0100 F=0100-01-03 12:00:00 yy=00 c=1/3/0100 12:00:00 PM Dec=100/1/3 DOW=1 V=1/3/100 12:00:00 PM | 1/3/100 12:00:00 PM | 1/3/100 12:00:00 PM
y100 before [-657434.5] DTS=1/1/0100 12:00:00 PM DS=1/1/0100 F=0100-01-01 12:00:00 yy=00 c=1/1/0100 12:00:00 PM Dec=100/1/1 DOW=6 V=1/1/100 12:00:00 PM | 1/1/100 12:00:00 PM | 1/1/100 12:00:00 PM
y99 [-657435] DTS=12/31/0099 DS=12/31/0099 F=0099-12-31 00:00:00 yy=99 c=12/31/0099 Dec=99/12/31 DOW=5 V EVariantInvalidArgError: Invalid argument
y101 [-657007] DTS=3/4/0101 DS=3/4/0101 F=0101-03-04 00:00:00 yy=01 c=3/4/0101 Dec=101/3/4 DOW=6 V=3/4/101 | 3/4/101 | 3/4/101
y999 [-328717] DTS=12/31/0999 DS=12/31/0999 F=0999-12-31 00:00:00 yy=99 c=12/31/0999 Dec=999/12/31 DOW=3 V=12/31/999 | 12/31/999 | 12/31/999
y999 to 1000 [-328716.25] DTS=1/1/1000 6:00:00 AM DS=1/1/1000 F=1000-01-01 06:00:00 yy=00 c=1/1/1000 6:00:00 AM Dec=1000/1/1 DOW=4 V=1/1/1000 6:00:00 AM | 1/1/1000 6:00:00 AM | 1/1/1000 6:00:00 AM
y1000 [-328716] DTS=1/1/1000 DS=1/1/1000 F=1000-01-01 00:00:00 yy=00 c=1/1/1000 Dec=1000/1/1 DOW=4 V=1/1/1000 | 1/1/1000 | 1/1/1000
y1 [-693593] DTS=1/1/0001 DS=1/1/0001 F=0001-01-01 00:00:00 yy=01 c=1/1/0001 Dec=1/1/1 DOW=2 V EVariantInvalidArgError: Invalid argument
y1899 [0] DTS=12/30/1899 DS=12/30/1899 F=1899-12-30 00:00:00 yy=99 c=12/30/1899 Dec=1899/12/30 DOW=7 V=12:00:00 AM | 12:00:00 AM | 12:00:00 AM
y9999 [2958465] DTS=12/31/9999 DS=12/31/9999 F=9999-12-31 00:00:00 yy=99 c=12/31/9999 Dec=9999/12/31 DOW=6 V=12/31/9999 | 12/31/9999 | 12/31/9999
y9999 late [2958465.999999] DTS=12/31/9999 11:59:59 PM DS=12/31/9999 F=9999-12-31 23:59:59 yy=99 c=12/31/9999 11:59:59 PM Dec=9999/12/31 DOW=6 V=12/31/9999 11:59:59 PM | 12/31/9999 11:59:59 PM | 12/31/9999 11:59:59 PM
y10000 [2958466] DTS=1/1/10000 DS=1/1/10000 F=10000-01-01 00:00:00 yy=00 c=1/1/10000 Dec=10000/1/1 DOW=7 V EVariantInvalidArgError: Invalid argument
y10000 noon [2958466.5] DTS=1/1/10000 12:00:00 PM DS=1/1/10000 F=10000-01-01 12:00:00 yy=00 c=1/1/10000 12:00:00 PM Dec=10000/1/1 DOW=7 V EVariantInvalidArgError: Invalid argument
y10000 end [2958831] DTS=12/31/10000 DS=12/31/10000 F=10000-12-31 00:00:00 yy=00 c=12/31/10000 Dec=10000/12/31 DOW=1 V EVariantInvalidArgError: Invalid argument
3000000 [3000000] DTS=9/19/10113 DS=9/19/10113 F=10113-09-19 00:00:00 yy=13 c=9/19/10113 Dec=10113/9/19 DOW=3 V EVariantInvalidArgError: Invalid argument
before y1 [-693594] DTS=0/0/0000 DS=0/0/0000 F=0000-00-00 00:00:00 yy=00 c=0/0/0000 Dec=0/0/0 DOW=1 V EVariantInvalidArgError: Invalid argument
[2958466] Dec=10000/1/1 dow=7 leap=TRUE DTS=1/1/10000 DOW=7
[3652059] Dec=11898/12/29 dow=5 leap=FALSE DTS=12/29/11898 DOW=5
[23242000] Dec=65534/6/7 dow=5 leap=FALSE DTS=6/7/65534 DOW=5
[23242400] Dec=65535/7/12 dow=6 leap=FALSE DTS=7/12/65535 DOW=6
[100000000] Dec=13546/9/11 dow=2 leap=FALSE DTS=9/11/13546 DOW=2
[1000000000] Dec=52831/1/2 dow=6 leap=FALSE DTS=1/2/52831 DOW=6
[2147483647] Dec=0/0/0 dow=0 leap=FALSE DTS=0/0/0000 DOW=65533
[10000000000] Dec=61439/12/16 dow=3 leap=FALSE DTS=12/16/61439 DOW=3
[100000000000] Dec=53716/6/10 dow=4 leap=TRUE DTS=6/10/53716 DOW=4
[-693593] Dec=1/1/1 dow=2 leap=FALSE DTS=1/1/0001 DOW=2
[-693593.5] Dec=1/1/1 dow=2 leap=FALSE DTS=1/1/0001 12:00:00 PM DOW=2
[-693594] Dec=0/0/0 dow=0 leap=FALSE DTS=0/0/0000 DOW=1
[-1000000000] Dec=0/0/0 dow=0 leap=FALSE DTS=0/0/0000 DOW=1
*)
