using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YFex;

/// <summary>
/// A country or territory of ISO 3166-1 (gallery review 2026-11-28, value-inputs ⚑VI16): the member name is the alpha-2
/// code (<c>Country.BR</c>), the underlying value the ISO numeric code (<c>(int)Country.BR == 76</c>), the alpha-3 code is
/// <c>country.Alpha3</c>. In core because infrastructure names countries: phone numbering plans,
/// flags, currencies, addresses. Names are not here: a screen shows the name in its reader's language (the UI gets it from
/// .NET's region data).
/// </summary>
/// <remarks>
/// The 249 officially assigned codes (ISO 3166-1, as published in the ISO 3166 Online Browsing Platform; table from
/// github.com/lukes/ISO-3166-Countries-with-Regional-Codes, 2026-11-28). User-assigned codes (<c>XK</c> for Kosovo,
/// <c>EU</c>) are not members. JSON: the alpha-2 code as a string (<c>"BR"</c>); the alpha-3 code and the number are read
/// too.
/// </remarks>
/// <example><code>
/// Country.BR.Alpha3;                        // "BRA"
/// Country.TryParseCountry("bra", out var c);  // Country.BR (alpha-2, alpha-3 or the numeric code, any case)
/// (Country)76;                              // Country.BR
/// </code></example>
[JsonConverter(typeof(CountryJsonConverter))]
public enum Country : ushort
{
    /// <summary>Andorra.</summary>
    AD = 20,
    /// <summary>United Arab Emirates.</summary>
    AE = 784,
    /// <summary>Afghanistan.</summary>
    AF = 4,
    /// <summary>Antigua and Barbuda.</summary>
    AG = 28,
    /// <summary>Anguilla.</summary>
    AI = 660,
    /// <summary>Albania.</summary>
    AL = 8,
    /// <summary>Armenia.</summary>
    AM = 51,
    /// <summary>Angola.</summary>
    AO = 24,
    /// <summary>Antarctica.</summary>
    AQ = 10,
    /// <summary>Argentina.</summary>
    AR = 32,
    /// <summary>American Samoa.</summary>
    AS = 16,
    /// <summary>Austria.</summary>
    AT = 40,
    /// <summary>Australia.</summary>
    AU = 36,
    /// <summary>Aruba.</summary>
    AW = 533,
    /// <summary>Åland Islands.</summary>
    AX = 248,
    /// <summary>Azerbaijan.</summary>
    AZ = 31,
    /// <summary>Bosnia and Herzegovina.</summary>
    BA = 70,
    /// <summary>Barbados.</summary>
    BB = 52,
    /// <summary>Bangladesh.</summary>
    BD = 50,
    /// <summary>Belgium.</summary>
    BE = 56,
    /// <summary>Burkina Faso.</summary>
    BF = 854,
    /// <summary>Bulgaria.</summary>
    BG = 100,
    /// <summary>Bahrain.</summary>
    BH = 48,
    /// <summary>Burundi.</summary>
    BI = 108,
    /// <summary>Benin.</summary>
    BJ = 204,
    /// <summary>Saint Barthélemy.</summary>
    BL = 652,
    /// <summary>Bermuda.</summary>
    BM = 60,
    /// <summary>Brunei Darussalam.</summary>
    BN = 96,
    /// <summary>Bolivia, Plurinational State of.</summary>
    BO = 68,
    /// <summary>Bonaire, Sint Eustatius and Saba.</summary>
    BQ = 535,
    /// <summary>Brazil.</summary>
    BR = 76,
    /// <summary>Bahamas.</summary>
    BS = 44,
    /// <summary>Bhutan.</summary>
    BT = 64,
    /// <summary>Bouvet Island.</summary>
    BV = 74,
    /// <summary>Botswana.</summary>
    BW = 72,
    /// <summary>Belarus.</summary>
    BY = 112,
    /// <summary>Belize.</summary>
    BZ = 84,
    /// <summary>Canada.</summary>
    CA = 124,
    /// <summary>Cocos (Keeling) Islands.</summary>
    CC = 166,
    /// <summary>Congo, Democratic Republic of the.</summary>
    CD = 180,
    /// <summary>Central African Republic.</summary>
    CF = 140,
    /// <summary>Congo.</summary>
    CG = 178,
    /// <summary>Switzerland.</summary>
    CH = 756,
    /// <summary>Côte d'Ivoire.</summary>
    CI = 384,
    /// <summary>Cook Islands.</summary>
    CK = 184,
    /// <summary>Chile.</summary>
    CL = 152,
    /// <summary>Cameroon.</summary>
    CM = 120,
    /// <summary>China.</summary>
    CN = 156,
    /// <summary>Colombia.</summary>
    CO = 170,
    /// <summary>Costa Rica.</summary>
    CR = 188,
    /// <summary>Cuba.</summary>
    CU = 192,
    /// <summary>Cabo Verde.</summary>
    CV = 132,
    /// <summary>Curaçao.</summary>
    CW = 531,
    /// <summary>Christmas Island.</summary>
    CX = 162,
    /// <summary>Cyprus.</summary>
    CY = 196,
    /// <summary>Czechia.</summary>
    CZ = 203,
    /// <summary>Germany.</summary>
    DE = 276,
    /// <summary>Djibouti.</summary>
    DJ = 262,
    /// <summary>Denmark.</summary>
    DK = 208,
    /// <summary>Dominica.</summary>
    DM = 212,
    /// <summary>Dominican Republic.</summary>
    DO = 214,
    /// <summary>Algeria.</summary>
    DZ = 12,
    /// <summary>Ecuador.</summary>
    EC = 218,
    /// <summary>Estonia.</summary>
    EE = 233,
    /// <summary>Egypt.</summary>
    EG = 818,
    /// <summary>Western Sahara.</summary>
    EH = 732,
    /// <summary>Eritrea.</summary>
    ER = 232,
    /// <summary>Spain.</summary>
    ES = 724,
    /// <summary>Ethiopia.</summary>
    ET = 231,
    /// <summary>Finland.</summary>
    FI = 246,
    /// <summary>Fiji.</summary>
    FJ = 242,
    /// <summary>Falkland Islands (Malvinas).</summary>
    FK = 238,
    /// <summary>Micronesia, Federated States of.</summary>
    FM = 583,
    /// <summary>Faroe Islands.</summary>
    FO = 234,
    /// <summary>France.</summary>
    FR = 250,
    /// <summary>Gabon.</summary>
    GA = 266,
    /// <summary>United Kingdom of Great Britain and Northern Ireland.</summary>
    GB = 826,
    /// <summary>Grenada.</summary>
    GD = 308,
    /// <summary>Georgia.</summary>
    GE = 268,
    /// <summary>French Guiana.</summary>
    GF = 254,
    /// <summary>Guernsey.</summary>
    GG = 831,
    /// <summary>Ghana.</summary>
    GH = 288,
    /// <summary>Gibraltar.</summary>
    GI = 292,
    /// <summary>Greenland.</summary>
    GL = 304,
    /// <summary>Gambia.</summary>
    GM = 270,
    /// <summary>Guinea.</summary>
    GN = 324,
    /// <summary>Guadeloupe.</summary>
    GP = 312,
    /// <summary>Equatorial Guinea.</summary>
    GQ = 226,
    /// <summary>Greece.</summary>
    GR = 300,
    /// <summary>South Georgia and the South Sandwich Islands.</summary>
    GS = 239,
    /// <summary>Guatemala.</summary>
    GT = 320,
    /// <summary>Guam.</summary>
    GU = 316,
    /// <summary>Guinea-Bissau.</summary>
    GW = 624,
    /// <summary>Guyana.</summary>
    GY = 328,
    /// <summary>Hong Kong.</summary>
    HK = 344,
    /// <summary>Heard Island and McDonald Islands.</summary>
    HM = 334,
    /// <summary>Honduras.</summary>
    HN = 340,
    /// <summary>Croatia.</summary>
    HR = 191,
    /// <summary>Haiti.</summary>
    HT = 332,
    /// <summary>Hungary.</summary>
    HU = 348,
    /// <summary>Indonesia.</summary>
    ID = 360,
    /// <summary>Ireland.</summary>
    IE = 372,
    /// <summary>Israel.</summary>
    IL = 376,
    /// <summary>Isle of Man.</summary>
    IM = 833,
    /// <summary>India.</summary>
    IN = 356,
    /// <summary>British Indian Ocean Territory.</summary>
    IO = 86,
    /// <summary>Iraq.</summary>
    IQ = 368,
    /// <summary>Iran, Islamic Republic of.</summary>
    IR = 364,
    /// <summary>Iceland.</summary>
    IS = 352,
    /// <summary>Italy.</summary>
    IT = 380,
    /// <summary>Jersey.</summary>
    JE = 832,
    /// <summary>Jamaica.</summary>
    JM = 388,
    /// <summary>Jordan.</summary>
    JO = 400,
    /// <summary>Japan.</summary>
    JP = 392,
    /// <summary>Kenya.</summary>
    KE = 404,
    /// <summary>Kyrgyzstan.</summary>
    KG = 417,
    /// <summary>Cambodia.</summary>
    KH = 116,
    /// <summary>Kiribati.</summary>
    KI = 296,
    /// <summary>Comoros.</summary>
    KM = 174,
    /// <summary>Saint Kitts and Nevis.</summary>
    KN = 659,
    /// <summary>Korea, Democratic People's Republic of.</summary>
    KP = 408,
    /// <summary>Korea, Republic of.</summary>
    KR = 410,
    /// <summary>Kuwait.</summary>
    KW = 414,
    /// <summary>Cayman Islands.</summary>
    KY = 136,
    /// <summary>Kazakhstan.</summary>
    KZ = 398,
    /// <summary>Lao People's Democratic Republic.</summary>
    LA = 418,
    /// <summary>Lebanon.</summary>
    LB = 422,
    /// <summary>Saint Lucia.</summary>
    LC = 662,
    /// <summary>Liechtenstein.</summary>
    LI = 438,
    /// <summary>Sri Lanka.</summary>
    LK = 144,
    /// <summary>Liberia.</summary>
    LR = 430,
    /// <summary>Lesotho.</summary>
    LS = 426,
    /// <summary>Lithuania.</summary>
    LT = 440,
    /// <summary>Luxembourg.</summary>
    LU = 442,
    /// <summary>Latvia.</summary>
    LV = 428,
    /// <summary>Libya.</summary>
    LY = 434,
    /// <summary>Morocco.</summary>
    MA = 504,
    /// <summary>Monaco.</summary>
    MC = 492,
    /// <summary>Moldova, Republic of.</summary>
    MD = 498,
    /// <summary>Montenegro.</summary>
    ME = 499,
    /// <summary>Saint Martin (French part).</summary>
    MF = 663,
    /// <summary>Madagascar.</summary>
    MG = 450,
    /// <summary>Marshall Islands.</summary>
    MH = 584,
    /// <summary>North Macedonia.</summary>
    MK = 807,
    /// <summary>Mali.</summary>
    ML = 466,
    /// <summary>Myanmar.</summary>
    MM = 104,
    /// <summary>Mongolia.</summary>
    MN = 496,
    /// <summary>Macao.</summary>
    MO = 446,
    /// <summary>Northern Mariana Islands.</summary>
    MP = 580,
    /// <summary>Martinique.</summary>
    MQ = 474,
    /// <summary>Mauritania.</summary>
    MR = 478,
    /// <summary>Montserrat.</summary>
    MS = 500,
    /// <summary>Malta.</summary>
    MT = 470,
    /// <summary>Mauritius.</summary>
    MU = 480,
    /// <summary>Maldives.</summary>
    MV = 462,
    /// <summary>Malawi.</summary>
    MW = 454,
    /// <summary>Mexico.</summary>
    MX = 484,
    /// <summary>Malaysia.</summary>
    MY = 458,
    /// <summary>Mozambique.</summary>
    MZ = 508,
    /// <summary>Namibia.</summary>
    NA = 516,
    /// <summary>New Caledonia.</summary>
    NC = 540,
    /// <summary>Niger.</summary>
    NE = 562,
    /// <summary>Norfolk Island.</summary>
    NF = 574,
    /// <summary>Nigeria.</summary>
    NG = 566,
    /// <summary>Nicaragua.</summary>
    NI = 558,
    /// <summary>Netherlands, Kingdom of the.</summary>
    NL = 528,
    /// <summary>Norway.</summary>
    NO = 578,
    /// <summary>Nepal.</summary>
    NP = 524,
    /// <summary>Nauru.</summary>
    NR = 520,
    /// <summary>Niue.</summary>
    NU = 570,
    /// <summary>New Zealand.</summary>
    NZ = 554,
    /// <summary>Oman.</summary>
    OM = 512,
    /// <summary>Panama.</summary>
    PA = 591,
    /// <summary>Peru.</summary>
    PE = 604,
    /// <summary>French Polynesia.</summary>
    PF = 258,
    /// <summary>Papua New Guinea.</summary>
    PG = 598,
    /// <summary>Philippines.</summary>
    PH = 608,
    /// <summary>Pakistan.</summary>
    PK = 586,
    /// <summary>Poland.</summary>
    PL = 616,
    /// <summary>Saint Pierre and Miquelon.</summary>
    PM = 666,
    /// <summary>Pitcairn.</summary>
    PN = 612,
    /// <summary>Puerto Rico.</summary>
    PR = 630,
    /// <summary>Palestine, State of.</summary>
    PS = 275,
    /// <summary>Portugal.</summary>
    PT = 620,
    /// <summary>Palau.</summary>
    PW = 585,
    /// <summary>Paraguay.</summary>
    PY = 600,
    /// <summary>Qatar.</summary>
    QA = 634,
    /// <summary>Réunion.</summary>
    RE = 638,
    /// <summary>Romania.</summary>
    RO = 642,
    /// <summary>Serbia.</summary>
    RS = 688,
    /// <summary>Russian Federation.</summary>
    RU = 643,
    /// <summary>Rwanda.</summary>
    RW = 646,
    /// <summary>Saudi Arabia.</summary>
    SA = 682,
    /// <summary>Solomon Islands.</summary>
    SB = 90,
    /// <summary>Seychelles.</summary>
    SC = 690,
    /// <summary>Sudan.</summary>
    SD = 729,
    /// <summary>Sweden.</summary>
    SE = 752,
    /// <summary>Singapore.</summary>
    SG = 702,
    /// <summary>Saint Helena, Ascension and Tristan da Cunha.</summary>
    SH = 654,
    /// <summary>Slovenia.</summary>
    SI = 705,
    /// <summary>Svalbard and Jan Mayen.</summary>
    SJ = 744,
    /// <summary>Slovakia.</summary>
    SK = 703,
    /// <summary>Sierra Leone.</summary>
    SL = 694,
    /// <summary>San Marino.</summary>
    SM = 674,
    /// <summary>Senegal.</summary>
    SN = 686,
    /// <summary>Somalia.</summary>
    SO = 706,
    /// <summary>Suriname.</summary>
    SR = 740,
    /// <summary>South Sudan.</summary>
    SS = 728,
    /// <summary>Sao Tome and Principe.</summary>
    ST = 678,
    /// <summary>El Salvador.</summary>
    SV = 222,
    /// <summary>Sint Maarten (Dutch part).</summary>
    SX = 534,
    /// <summary>Syrian Arab Republic.</summary>
    SY = 760,
    /// <summary>Eswatini.</summary>
    SZ = 748,
    /// <summary>Turks and Caicos Islands.</summary>
    TC = 796,
    /// <summary>Chad.</summary>
    TD = 148,
    /// <summary>French Southern Territories.</summary>
    TF = 260,
    /// <summary>Togo.</summary>
    TG = 768,
    /// <summary>Thailand.</summary>
    TH = 764,
    /// <summary>Tajikistan.</summary>
    TJ = 762,
    /// <summary>Tokelau.</summary>
    TK = 772,
    /// <summary>Timor-Leste.</summary>
    TL = 626,
    /// <summary>Turkmenistan.</summary>
    TM = 795,
    /// <summary>Tunisia.</summary>
    TN = 788,
    /// <summary>Tonga.</summary>
    TO = 776,
    /// <summary>Türkiye.</summary>
    TR = 792,
    /// <summary>Trinidad and Tobago.</summary>
    TT = 780,
    /// <summary>Tuvalu.</summary>
    TV = 798,
    /// <summary>Taiwan, Province of China.</summary>
    TW = 158,
    /// <summary>Tanzania, United Republic of.</summary>
    TZ = 834,
    /// <summary>Ukraine.</summary>
    UA = 804,
    /// <summary>Uganda.</summary>
    UG = 800,
    /// <summary>United States Minor Outlying Islands.</summary>
    UM = 581,
    /// <summary>United States of America.</summary>
    US = 840,
    /// <summary>Uruguay.</summary>
    UY = 858,
    /// <summary>Uzbekistan.</summary>
    UZ = 860,
    /// <summary>Holy See.</summary>
    VA = 336,
    /// <summary>Saint Vincent and the Grenadines.</summary>
    VC = 670,
    /// <summary>Venezuela, Bolivarian Republic of.</summary>
    VE = 862,
    /// <summary>Virgin Islands (British).</summary>
    VG = 92,
    /// <summary>Virgin Islands (U.S.).</summary>
    VI = 850,
    /// <summary>Viet Nam.</summary>
    VN = 704,
    /// <summary>Vanuatu.</summary>
    VU = 548,
    /// <summary>Wallis and Futuna.</summary>
    WF = 876,
    /// <summary>Samoa.</summary>
    WS = 882,
    /// <summary>Yemen.</summary>
    YE = 887,
    /// <summary>Mayotte.</summary>
    YT = 175,
    /// <summary>South Africa.</summary>
    ZA = 710,
    /// <summary>Zambia.</summary>
    ZM = 894,
    /// <summary>Zimbabwe.</summary>
    ZW = 716,
}

/// <summary>Codes and parsing of <see cref="Country"/>.</summary>
public static class CountryExtensions
{
    private static readonly (Country Country, string Alpha3)[] s_codes =
    [
        (Country.AD, "AND"),
        (Country.AE, "ARE"),
        (Country.AF, "AFG"),
        (Country.AG, "ATG"),
        (Country.AI, "AIA"),
        (Country.AL, "ALB"),
        (Country.AM, "ARM"),
        (Country.AO, "AGO"),
        (Country.AQ, "ATA"),
        (Country.AR, "ARG"),
        (Country.AS, "ASM"),
        (Country.AT, "AUT"),
        (Country.AU, "AUS"),
        (Country.AW, "ABW"),
        (Country.AX, "ALA"),
        (Country.AZ, "AZE"),
        (Country.BA, "BIH"),
        (Country.BB, "BRB"),
        (Country.BD, "BGD"),
        (Country.BE, "BEL"),
        (Country.BF, "BFA"),
        (Country.BG, "BGR"),
        (Country.BH, "BHR"),
        (Country.BI, "BDI"),
        (Country.BJ, "BEN"),
        (Country.BL, "BLM"),
        (Country.BM, "BMU"),
        (Country.BN, "BRN"),
        (Country.BO, "BOL"),
        (Country.BQ, "BES"),
        (Country.BR, "BRA"),
        (Country.BS, "BHS"),
        (Country.BT, "BTN"),
        (Country.BV, "BVT"),
        (Country.BW, "BWA"),
        (Country.BY, "BLR"),
        (Country.BZ, "BLZ"),
        (Country.CA, "CAN"),
        (Country.CC, "CCK"),
        (Country.CD, "COD"),
        (Country.CF, "CAF"),
        (Country.CG, "COG"),
        (Country.CH, "CHE"),
        (Country.CI, "CIV"),
        (Country.CK, "COK"),
        (Country.CL, "CHL"),
        (Country.CM, "CMR"),
        (Country.CN, "CHN"),
        (Country.CO, "COL"),
        (Country.CR, "CRI"),
        (Country.CU, "CUB"),
        (Country.CV, "CPV"),
        (Country.CW, "CUW"),
        (Country.CX, "CXR"),
        (Country.CY, "CYP"),
        (Country.CZ, "CZE"),
        (Country.DE, "DEU"),
        (Country.DJ, "DJI"),
        (Country.DK, "DNK"),
        (Country.DM, "DMA"),
        (Country.DO, "DOM"),
        (Country.DZ, "DZA"),
        (Country.EC, "ECU"),
        (Country.EE, "EST"),
        (Country.EG, "EGY"),
        (Country.EH, "ESH"),
        (Country.ER, "ERI"),
        (Country.ES, "ESP"),
        (Country.ET, "ETH"),
        (Country.FI, "FIN"),
        (Country.FJ, "FJI"),
        (Country.FK, "FLK"),
        (Country.FM, "FSM"),
        (Country.FO, "FRO"),
        (Country.FR, "FRA"),
        (Country.GA, "GAB"),
        (Country.GB, "GBR"),
        (Country.GD, "GRD"),
        (Country.GE, "GEO"),
        (Country.GF, "GUF"),
        (Country.GG, "GGY"),
        (Country.GH, "GHA"),
        (Country.GI, "GIB"),
        (Country.GL, "GRL"),
        (Country.GM, "GMB"),
        (Country.GN, "GIN"),
        (Country.GP, "GLP"),
        (Country.GQ, "GNQ"),
        (Country.GR, "GRC"),
        (Country.GS, "SGS"),
        (Country.GT, "GTM"),
        (Country.GU, "GUM"),
        (Country.GW, "GNB"),
        (Country.GY, "GUY"),
        (Country.HK, "HKG"),
        (Country.HM, "HMD"),
        (Country.HN, "HND"),
        (Country.HR, "HRV"),
        (Country.HT, "HTI"),
        (Country.HU, "HUN"),
        (Country.ID, "IDN"),
        (Country.IE, "IRL"),
        (Country.IL, "ISR"),
        (Country.IM, "IMN"),
        (Country.IN, "IND"),
        (Country.IO, "IOT"),
        (Country.IQ, "IRQ"),
        (Country.IR, "IRN"),
        (Country.IS, "ISL"),
        (Country.IT, "ITA"),
        (Country.JE, "JEY"),
        (Country.JM, "JAM"),
        (Country.JO, "JOR"),
        (Country.JP, "JPN"),
        (Country.KE, "KEN"),
        (Country.KG, "KGZ"),
        (Country.KH, "KHM"),
        (Country.KI, "KIR"),
        (Country.KM, "COM"),
        (Country.KN, "KNA"),
        (Country.KP, "PRK"),
        (Country.KR, "KOR"),
        (Country.KW, "KWT"),
        (Country.KY, "CYM"),
        (Country.KZ, "KAZ"),
        (Country.LA, "LAO"),
        (Country.LB, "LBN"),
        (Country.LC, "LCA"),
        (Country.LI, "LIE"),
        (Country.LK, "LKA"),
        (Country.LR, "LBR"),
        (Country.LS, "LSO"),
        (Country.LT, "LTU"),
        (Country.LU, "LUX"),
        (Country.LV, "LVA"),
        (Country.LY, "LBY"),
        (Country.MA, "MAR"),
        (Country.MC, "MCO"),
        (Country.MD, "MDA"),
        (Country.ME, "MNE"),
        (Country.MF, "MAF"),
        (Country.MG, "MDG"),
        (Country.MH, "MHL"),
        (Country.MK, "MKD"),
        (Country.ML, "MLI"),
        (Country.MM, "MMR"),
        (Country.MN, "MNG"),
        (Country.MO, "MAC"),
        (Country.MP, "MNP"),
        (Country.MQ, "MTQ"),
        (Country.MR, "MRT"),
        (Country.MS, "MSR"),
        (Country.MT, "MLT"),
        (Country.MU, "MUS"),
        (Country.MV, "MDV"),
        (Country.MW, "MWI"),
        (Country.MX, "MEX"),
        (Country.MY, "MYS"),
        (Country.MZ, "MOZ"),
        (Country.NA, "NAM"),
        (Country.NC, "NCL"),
        (Country.NE, "NER"),
        (Country.NF, "NFK"),
        (Country.NG, "NGA"),
        (Country.NI, "NIC"),
        (Country.NL, "NLD"),
        (Country.NO, "NOR"),
        (Country.NP, "NPL"),
        (Country.NR, "NRU"),
        (Country.NU, "NIU"),
        (Country.NZ, "NZL"),
        (Country.OM, "OMN"),
        (Country.PA, "PAN"),
        (Country.PE, "PER"),
        (Country.PF, "PYF"),
        (Country.PG, "PNG"),
        (Country.PH, "PHL"),
        (Country.PK, "PAK"),
        (Country.PL, "POL"),
        (Country.PM, "SPM"),
        (Country.PN, "PCN"),
        (Country.PR, "PRI"),
        (Country.PS, "PSE"),
        (Country.PT, "PRT"),
        (Country.PW, "PLW"),
        (Country.PY, "PRY"),
        (Country.QA, "QAT"),
        (Country.RE, "REU"),
        (Country.RO, "ROU"),
        (Country.RS, "SRB"),
        (Country.RU, "RUS"),
        (Country.RW, "RWA"),
        (Country.SA, "SAU"),
        (Country.SB, "SLB"),
        (Country.SC, "SYC"),
        (Country.SD, "SDN"),
        (Country.SE, "SWE"),
        (Country.SG, "SGP"),
        (Country.SH, "SHN"),
        (Country.SI, "SVN"),
        (Country.SJ, "SJM"),
        (Country.SK, "SVK"),
        (Country.SL, "SLE"),
        (Country.SM, "SMR"),
        (Country.SN, "SEN"),
        (Country.SO, "SOM"),
        (Country.SR, "SUR"),
        (Country.SS, "SSD"),
        (Country.ST, "STP"),
        (Country.SV, "SLV"),
        (Country.SX, "SXM"),
        (Country.SY, "SYR"),
        (Country.SZ, "SWZ"),
        (Country.TC, "TCA"),
        (Country.TD, "TCD"),
        (Country.TF, "ATF"),
        (Country.TG, "TGO"),
        (Country.TH, "THA"),
        (Country.TJ, "TJK"),
        (Country.TK, "TKL"),
        (Country.TL, "TLS"),
        (Country.TM, "TKM"),
        (Country.TN, "TUN"),
        (Country.TO, "TON"),
        (Country.TR, "TUR"),
        (Country.TT, "TTO"),
        (Country.TV, "TUV"),
        (Country.TW, "TWN"),
        (Country.TZ, "TZA"),
        (Country.UA, "UKR"),
        (Country.UG, "UGA"),
        (Country.UM, "UMI"),
        (Country.US, "USA"),
        (Country.UY, "URY"),
        (Country.UZ, "UZB"),
        (Country.VA, "VAT"),
        (Country.VC, "VCT"),
        (Country.VE, "VEN"),
        (Country.VG, "VGB"),
        (Country.VI, "VIR"),
        (Country.VN, "VNM"),
        (Country.VU, "VUT"),
        (Country.WF, "WLF"),
        (Country.WS, "WSM"),
        (Country.YE, "YEM"),
        (Country.YT, "MYT"),
        (Country.ZA, "ZAF"),
        (Country.ZM, "ZMB"),
        (Country.ZW, "ZWE"),
    ];

    private static readonly FrozenDictionary<Country, string> s_alpha3 =
        s_codes.ToFrozenDictionary(static c => c.Country, static c => c.Alpha3);

    private static readonly FrozenDictionary<string, Country> s_byCode = s_codes
        .SelectMany(static c => new[] { (Code: c.Country.ToString(), c.Country), (Code: c.Alpha3, c.Country) })
        .ToFrozenDictionary(static c => c.Code, static c => c.Country, StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<string, Country>.AlternateLookup<ReadOnlySpan<char>> s_byCodeSpan =
        s_byCode.GetAlternateLookup<ReadOnlySpan<char>>();

    /// <summary>Every country, ordered by alpha-2 code.</summary>
    public static IReadOnlyList<Country> All { get; } = [.. s_codes.Select(static c => c.Country)];

    extension(Country country)
    {
        /// <summary>The two-letter code (<c>"BR"</c>).</summary>
        public string Alpha2 => country.IsAssigned ? country.ToString() : string.Empty;

        /// <summary>The three-letter code (<c>"BRA"</c>).</summary>
        public string Alpha3 => s_alpha3.TryGetValue(country, out var code) ? code : string.Empty;

        /// <summary>The ISO numeric code (<c>76</c>): the underlying value.</summary>
        public int NumericCode => (int)country;

        /// <summary>True for the 249 assigned codes (false for <see langword="default"/> and undefined numbers).</summary>
        public bool IsAssigned => s_alpha3.ContainsKey(country);
    }

    // A static extension, not Country.TryParse: Enum.TryParse<TEnum> would win the lookup and read member names only.
    extension(Country)
    {
        /// <summary>Reads a country from its alpha-2 (<c>"br"</c>) or alpha-3 (<c>"BRA"</c>) code or its ISO number
        /// (<c>"076"</c>, <c>"76"</c>); case and surrounding spaces are ignored.</summary>
        public static bool TryParseCountry([NotNullWhen(true)] string? text, out Country country) =>
            TryParseCountry(text.AsSpan(), out country);

        /// <inheritdoc cref="TryParseCountry(string?, out Country)"/>
        public static bool TryParseCountry(ReadOnlySpan<char> text, out Country country)
        {
            text = text.Trim();
            if (text.Length is 2 or 3 && s_byCodeSpan.TryGetValue(text, out country)) return true;
            if (text.Length is > 0 and <= 3 &&
                ushort.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
                ((Country)number).IsAssigned)
            {
                country = (Country)number;
                return true;
            }
            country = default;
            return false;
        }
    }
}

/// <summary>JSON for <see cref="Country"/>: the alpha-2 code as a string; reads alpha-2, alpha-3 or the number.</summary>
public sealed class CountryJsonConverter : JsonConverter<Country>
{
    public override Country Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetUInt16(out var number) && ((Country)number).IsAssigned)
            return (Country)number;
        if (reader.TokenType == JsonTokenType.String && Country.TryParseCountry(reader.GetString(), out var country))
            return country;
        throw new JsonException("Expected an ISO 3166-1 country code.");
    }

    public override void Write(Utf8JsonWriter writer, Country value, JsonSerializerOptions options)
    {
        if (!value.IsAssigned) throw new JsonException($"{(int)value} is not an ISO 3166-1 country.");
        writer.WriteStringValue(value.Alpha2);
    }

    public override Country ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Country.TryParseCountry(reader.GetString(), out var country) ? country : throw new JsonException("Expected an ISO 3166-1 country code.");

    public override void WriteAsPropertyName(Utf8JsonWriter writer, Country value, JsonSerializerOptions options) =>
        writer.WritePropertyName(value.Alpha2);
}
