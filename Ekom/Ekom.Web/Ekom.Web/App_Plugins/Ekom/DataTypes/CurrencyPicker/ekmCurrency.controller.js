angular.module("umbraco").controller("Ekom.Currency", function ($scope, $routeParams) {

  if ($routeParams.section !== 'content') { return; }

  // ISO region followed by the ISO currency .NET's RegionInfo reports for it.
  var REGION_CURRENCIES =
    'ADEUR AEAED AFAFN AGXCD AIXCD ALALL AMAMD AOAOA ARARS ASUSD ATEUR AUAUD AWAWG AXEUR AZAZN BABAM BBBBD BDBDT BEEUR BFXOF ' +
    'BGEUR BHBHD BIBIF BJXOF BLEUR BMBMD BNBND BOBOB BQUSD BRBRL BSBSD BTBTN BWBWP BYBYN BZBZD CACAD CCAUD CDCDF CFXAF CGXAF ' +
    'CHCHF CIXOF CKNZD CLCLP CMXAF CNCNY COCOP CRCRC CUCUP CVCVE CWXCG CXAUD CYEUR CZCZK DEEUR DGUSD DJDJF DKDKK DMXCD DODOP ' +
    'DZDZD EAEUR ECUSD EEEUR EGEGP EHMAD ERERN ESEUR ETETB FIEUR FJFJD FKFKP FMUSD FODKK FREUR GAXAF GBGBP GDXCD GEGEL GFEUR ' +
    'GGGBP GHGHS GIGIP GLDKK GMGMD GNGNF GPEUR GQXAF GREUR GSGBP GTGTQ GUUSD GWXOF GYGYD HKHKD HNHNL HREUR HTHTG HUHUF ICEUR ' +
    'IDIDR IEEUR ILILS IMGBP ININR IOUSD IQIQD IRIRR ISISK ITEUR JEGBP JMJMD JOJOD JPJPY KEKES KGKGS KHKHR KIAUD KMKMF KNXCD ' +
    'KPKPW KRKRW KWKWD KYKYD KZKZT LALAK LBLBP LCXCD LICHF LKLKR LRLRD LSZAR LTEUR LUEUR LVEUR LYLYD MAMAD MCEUR MDMDL MEEUR ' +
    'MFEUR MGMGA MHUSD MKMKD MLXOF MMMMK MNMNT MOMOP MPUSD MQEUR MRMRU MSXCD MTEUR MUMUR MVMVR MWMWK MXMXN MYMYR MZMZN NANAD ' +
    'NCXPF NEXOF NFAUD NGNGN NINIO NLEUR NONOK NPNPR NRAUD NUNZD NZNZD OMOMR PAPAB PEPEN PFXPF PGPGK PHPHP PKPKR PLPLN PMEUR ' +
    'PNNZD PRUSD PSILS PTEUR PWUSD PYPYG QAQAR REEUR RORON RSRSD RURUB RWRWF SASAR SBSBD SCSCR SDSDG SESEK SGSGD SHSHP SIEUR ' +
    'SJNOK SKEUR SLSLE SMEUR SNXOF SOSOS SRSRD SSSSP STSTN SVUSD SXXCG SYSYP SZSZL TCUSD TDXAF TGXOF THTHB TJTJS TKNZD TLUSD ' +
    'TMTMT TNTND TOTOP TRTRY TTTTD TVAUD TWTWD TZTZS UAUAH UGUGX UMUSD USUSD UYUYU UZUZS VAEUR VCXCD VEVED VGUSD VIUSD VNVND ' +
    'VUVUV WFXPF WSWST XKEUR YEYER YTEUR ZAZAR ZMZMW ZWZWG';

  var SUGGESTED_CULTURES = ['is-IS', 'en-US', 'de-DE', 'en-GB', 'da-DK', 'sv-SE', 'nb-NO', 'pl-PL'];
  var MAX_RESULTS = 50;
  var PREVIEW_AMOUNT = 12345.678;
  var CUSTOM_FORMAT = 'custom';

  var regionCurrencies = {};
  REGION_CURRENCIES.split(' ').forEach(function (pair) {
    regionCurrencies[pair.slice(0, 2)] = pair.slice(2);
  });

  var cultureCache = null;

  function displayName(type, code) {
    try {
      return new Intl.DisplayNames(['en'], { type: type }).of(code) || code;
    } catch (e) {
      return code;
    }
  }

  // Describes a culture name such as is-IS, or returns null when it has no known currency.
  function describeCulture(culture) {
    try {
      var locale = new Intl.Locale((culture || '').trim());
      var code = locale.region ? regionCurrencies[locale.region] : null;

      if (!code) {
        return null;
      }

      return {
        culture: locale.toString(),
        language: locale.language,
        code: code,
        currencyName: displayName('currency', code),
        cultureName: displayName('language', locale.language) + ' (' + displayName('region', locale.region) + ')'
      };
    } catch (e) {
      return null;
    }
  }

  // One culture per region, in the region's most likely language.
  function knownCultures() {
    if (cultureCache !== null) {
      return cultureCache;
    }

    var cultures = [];

    Object.keys(regionCurrencies).forEach(function (region) {
      var language = 'en';

      try {
        language = new Intl.Locale('und-' + region).maximize().language;
      } catch (e) {
        // Keep the fallback language.
      }

      var described = describeCulture((language === 'und' ? 'en' : language) + '-' + region);

      if (described !== null) {
        cultures.push(described);
      }
    });

    cultureCache = cultures.sort(function (left, right) {
      return left.cultureName.localeCompare(right.cultureName, 'en');
    });

    return cultureCache;
  }

  function searchCultures(query) {
    var term = (query || '').trim().toLowerCase();
    var cultures = knownCultures();

    if (term.length === 0) {
      return SUGGESTED_CULTURES
        .map(function (culture) {
          return cultures.filter(function (item) { return item.culture === culture; })[0] || describeCulture(culture);
        })
        .filter(function (item) { return item != null; });
    }

    function rank(item) {
      var code = item.code.toLowerCase();
      var culture = item.culture.toLowerCase();

      if (code === term || culture === term) { return 0; }
      if (code.indexOf(term) === 0 || culture.indexOf(term) === 0) { return 1; }

      var names = (item.currencyName + ' ' + item.cultureName).toLowerCase();

      // "dan" should find Danish before Jordanian.
      if (names.split(/[\s()]+/).some(function (word) { return word.indexOf(term) === 0; })) { return 2; }
      if (names.indexOf(term) >= 0) { return 3; }
      return -1;
    }

    var results = cultures
      .map(function (item) { return { item: item, rank: rank(item) }; })
      .filter(function (result) { return result.rank >= 0; })
      .sort(function (left, right) { return left.rank - right.rank; })
      .map(function (result) { return result.item; });

    // A culture that is not the region's main one, such as fr-CH or en-IS, can be typed in full.
    if (/^[a-z]{2,3}(-[a-z]{4})?-[a-z]{2}$/i.test(term)) {
      var typed = describeCulture(term);

      if (typed !== null && !results.some(function (item) { return item.culture === typed.culture; })) {
        results.unshift(typed);
      }
    }

    return results.slice(0, MAX_RESULTS);
  }

  // The decimals a .NET currency format string (C, C0, C2) asks for, or null for other formats.
  function standardFormatDecimals(format) {
    var match = /^c(\d{0,2})$/i.exec((format || '').trim());

    if (match === null) {
      return null;
    }

    return match[1].length === 0 ? 'default' : parseInt(match[1], 10);
  }

  // An example price, or an empty string when the browser cannot format the culture the way .NET will.
  function previewPrice(described, format) {
    var decimals = standardFormatDecimals(format);

    if (described === null || decimals === null) {
      return '';
    }

    var digits = decimals === 'default' ? {} : { minimumFractionDigits: decimals, maximumFractionDigits: decimals };

    try {
      // Ekom writes Icelandic prices with its own culture ("kr", no decimals), which browsers often lack anyway.
      if (described.language === 'is') {
        return new Intl.NumberFormat('de-DE', decimals === 'default' ? { maximumFractionDigits: 0 } : digits).format(PREVIEW_AMOUNT) + ' kr';
      }

      if (Intl.NumberFormat.supportedLocalesOf([described.culture]).length === 0) {
        return '';
      }

      return new Intl.NumberFormat(described.culture, angular.extend({ style: 'currency', currency: described.code }, digits)).format(PREVIEW_AMOUNT);
    } catch (e) {
      return '';
    }
  }

  $scope.model.hideLabel = false;

  $scope.currencies = angular.isArray($scope.model.value) ? $scope.model.value : [];
  $scope.rows = [];
  $scope.search = { text: '', open: false, results: [], active: 0 };

  // Rows whose format select shows "Custom" although the stored format is still a standard one.
  var customFormatRows = {};

  function buildRows() {
    $scope.rows = $scope.currencies.map(function (item) {
      var described = describeCulture(item.currencyValue);
      var decimals = standardFormatDecimals(item.currencyFormat);
      var isCustom = decimals === null || customFormatRows[item.currencyValue] === true;
      var choice = isCustom ? CUSTOM_FORMAT : decimals === 'default' ? 'C' : 'C' + decimals;
      var options = [
        { value: 'C', label: 'Standard for the currency' },
        { value: 'C0', label: 'No decimals' },
        { value: 'C2', label: '2 decimals' }
      ];

      if (!isCustom && !options.some(function (option) { return option.value === choice; })) {
        options.push({ value: choice, label: decimals + ' decimals' });
      }

      options.push({ value: CUSTOM_FORMAT, label: 'Custom format' });

      return {
        item: item,
        info: described,
        label: described !== null ? described.code : item.currencyValue,
        options: options,
        choice: choice,
        isCustom: isCustom,
        customFormat: item.currencyFormat,
        preview: previewPrice(described, item.currencyFormat)
      };
    });
  }

  function commit() {
    $scope.currencies.forEach(function (item, index) {
      item.sort = index;
      // Earlier versions of this editor wrote the position to "Sort" as well.
      delete item.Sort;
    });

    $scope.model.value = $scope.currencies;
    buildRows();
  }

  function isAdded(culture) {
    return $scope.currencies.some(function (item) {
      return (item.currencyValue || '').toLowerCase() === culture.toLowerCase();
    });
  }

  $scope.isAdded = isAdded;

  $scope.move = function (index, step) {
    var target = index + step;

    if (target < 0 || target >= $scope.currencies.length) {
      return;
    }

    var moved = $scope.currencies[index];
    $scope.currencies[index] = $scope.currencies[target];
    $scope.currencies[target] = moved;
    commit();
  };

  $scope.removeCurrency = function (index) {
    delete customFormatRows[$scope.currencies[index].currencyValue];
    $scope.currencies.splice(index, 1);
    commit();
  };

  $scope.formatChanged = function (row) {
    if (row.choice === CUSTOM_FORMAT) {
      // Keeps the stored format until a custom one is typed.
      customFormatRows[row.item.currencyValue] = true;
    } else {
      delete customFormatRows[row.item.currencyValue];
      row.item.currencyFormat = row.choice;
    }

    commit();
  };

  $scope.customFormatChanged = function (row) {
    var format = (row.customFormat || '').trim();
    row.item.currencyFormat = format.length > 0 ? format : 'C';
    row.preview = previewPrice(row.info, row.item.currencyFormat);
    $scope.model.value = $scope.currencies;
  };

  $scope.openResults = function () {
    var search = $scope.search;
    search.results = searchCultures(search.text);
    search.active = 0;

    for (var i = 0; i < search.results.length; i += 1) {
      if (!isAdded(search.results[i].culture)) {
        search.active = i;
        break;
      }
    }

    search.open = true;
  };

  $scope.closeResults = function () {
    $scope.search.open = false;
  };

  $scope.addCurrency = function (item, $event) {
    if ($event) {
      // mousedown, so the choice is taken before the input loses focus and closes the list.
      $event.preventDefault();
    }

    if (!item || isAdded(item.culture)) {
      return;
    }

    $scope.search.text = '';
    $scope.search.open = false;
    $scope.currencies.push({ currencyFormat: 'C', currencyValue: item.culture, sort: $scope.currencies.length });
    commit();
  };

  $scope.searchKeydown = function ($event) {
    var search = $scope.search;

    if ($event.key === 'Escape') {
      search.open = false;
      return;
    }

    if ($event.key === 'ArrowDown' || $event.key === 'ArrowUp') {
      $event.preventDefault();

      if (!search.open) {
        $scope.openResults();
        return;
      }

      var step = $event.key === 'ArrowDown' ? 1 : -1;
      var next = search.active;

      for (var attempts = 0; attempts < search.results.length; attempts += 1) {
        next = (next + step + search.results.length) % search.results.length;

        if (!isAdded(search.results[next].culture)) {
          search.active = next;
          break;
        }
      }

      return;
    }

    if ($event.key === 'Enter') {
      // Never let Enter submit the surrounding backoffice form.
      $event.preventDefault();

      if (search.open) {
        $scope.addCurrency(search.results[search.active]);
      }
    }
  };

  buildRows();

});
