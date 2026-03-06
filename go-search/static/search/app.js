(function () {
  var searchInput = document.getElementById('search-input');
  var clearBtn = document.getElementById('clear-btn');
  var statusEl = document.getElementById('status');
  var resultsBody = document.getElementById('results-body');
  var resultsTable = document.getElementById('results-table');
  var detailPanel = document.getElementById('detail-panel');
  var detailFields = document.getElementById('detail-fields');
  var qrzLink = document.getElementById('qrz-link');

  var debounceTimer;
  var selectedMember = null;

  function apiBase() {
    return window.location.origin;
  }

  function fetchMembers(q) {
    var url = apiBase() + '/api/members';
    if (q) url += '?q=' + encodeURIComponent(q);
    return fetch(url).then(function (r) { return r.json(); });
  }

  function renderResults(members) {
    resultsBody.innerHTML = '';
    members.forEach(function (m) {
      var tr = document.createElement('tr');
      tr.dataset.call = m.callSign;
      tr.innerHTML =
        '<td>' + escapeHtml(m.skccNumber) + '</td>' +
        '<td>' + escapeHtml(m.callSign) + '</td>' +
        '<td>' + escapeHtml(m.name) + '</td>' +
        '<td>' + escapeHtml(m.city) + '</td>' +
        '<td>' + escapeHtml(m.state) + '</td>' +
        '<td>' + escapeHtml(m.previousCallSigns || '') + '</td>' +
        '<td>' + escapeHtml(m.membershipDate || '') + '</td>';
      tr.addEventListener('click', function () {
        selectMember(m);
        document.querySelectorAll('.results-table tbody tr.selected').forEach(function (r) { r.classList.remove('selected'); });
        tr.classList.add('selected');
      });
      resultsBody.appendChild(tr);
    });
  }

  function escapeHtml(s) {
    if (s == null) return '';
    var div = document.createElement('div');
    div.textContent = s;
    return div.innerHTML;
  }

  function selectMember(m) {
    selectedMember = m;
    detailPanel.hidden = false;
    var baseCall = (m.callSign || '').replace(/\/SK$/i, '').replace(/\/EX$/i, '').trim();
    var qrz = 'https://www.qrz.com/db/' + encodeURIComponent(baseCall);
    qrzLink.href = qrz;
    detailFields.innerHTML =
      '<dt>SKCC #</dt><dd>' + escapeHtml(m.skccNumber) + '</dd>' +
      '<dt>Call</dt><dd>' + escapeHtml(m.callSign) + '</dd>' +
      '<dt>Name</dt><dd>' + escapeHtml(m.name) + '</dd>' +
      '<dt>QTH</dt><dd>' + escapeHtml(m.city + (m.state ? ', ' + m.state : '')) + '</dd>' +
      '<dt>Since</dt><dd>' + escapeHtml(m.membershipDate || '') + '</dd>';
  }

  function runSearch() {
    var q = (searchInput.value || '').trim();
    if (!q) {
      resultsBody.innerHTML = '';
      statusEl.textContent = 'Type to search members.';
      detailPanel.hidden = true;
      selectedMember = null;
      return;
    }

    fetchMembers(q).then(function (members) {
      renderResults(members);
      statusEl.textContent = 'Found ' + members.length + ' matching members';
      detailPanel.hidden = true;
      selectedMember = null;
    }).catch(function (err) {
      statusEl.textContent = 'Error loading members.';
      resultsBody.innerHTML = '';
    });
  }

  searchInput.addEventListener('input', function () {
    clearTimeout(debounceTimer);
    debounceTimer = setTimeout(runSearch, 300);
  });

  searchInput.addEventListener('keydown', function (e) {
    if (e.key === 'Enter') {
      clearTimeout(debounceTimer);
      runSearch();
    }
  });

  clearBtn.addEventListener('click', function () {
    searchInput.value = '';
    runSearch();
  });

  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
      e.preventDefault();
      searchInput.value = '';
      runSearch();
      searchInput.focus();
    }
  });
})();
