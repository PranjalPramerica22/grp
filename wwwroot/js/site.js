// =============================================
// Task Tracker - Site JavaScript
// =============================================

$(document).ready(function () {

    // === Sidebar Toggle ===
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');
    const hamburger = document.getElementById('hamburgerBtn');

    if (hamburger) {
        hamburger.addEventListener('click', function () {
            sidebar.classList.toggle('show');
            overlay.classList.toggle('show');
        });
    }

    if (overlay) {
        overlay.addEventListener('click', function () {
            sidebar.classList.remove('show');
            overlay.classList.remove('show');
        });
    }

    // === Toastr Configuration ===
    if (typeof toastr !== 'undefined') {
        toastr.options = {
            closeButton: true,
            progressBar: true,
            positionClass: 'toast-top-right',
            timeOut: 4000,
            showEasing: 'swing',
            hideEasing: 'linear',
            showDuration: 300,
            hideDuration: 500
        };
    }

    // === Auto-dismiss alerts ===
    setTimeout(function () {
        $('.alert-dismissible').fadeOut('slow');
    }, 5000);

    // === Loading Overlay ===
    $(document).on('submit', 'form:not(.no-spinner)', function () {
        showLoading();
    });

    // === SweetAlert2 Confirmation ===
    $(document).on('click', '.btn-confirm', function (e) {
        e.preventDefault();
        var href = $(this).attr('href') || '#';
        var message = $(this).data('confirm-message') || 'Are you sure you want to proceed?';
        var title = $(this).data('confirm-title') || 'Confirm Action';

        Swal.fire({
            title: title,
            text: message,
            icon: 'warning',
            showCancelButton: true,
            confirmButtonColor: '#3f51b5',
            cancelButtonColor: '#6c757d',
            confirmButtonText: 'Yes, proceed',
            cancelButtonText: 'Cancel'
        }).then((result) => {
            if (result.isConfirmed) {
                window.location.href = href;
            }
        });
    });

    // === DataTable Default Config ===
    if ($.fn.DataTable) {
        $.extend($.fn.dataTable.defaults, {
            pageLength: 15,
            language: {
                search: '',
                searchPlaceholder: 'Search...',
                lengthMenu: 'Show _MENU_',
                info: 'Showing _START_ to _END_ of _TOTAL_',
                paginate: {
                    previous: '<i class="fas fa-chevron-left"></i>',
                    next: '<i class="fas fa-chevron-right"></i>'
                }
            }
        });
    }
});

// === Helper Functions ===
function showLoading() {
    var el = document.querySelector('.loading-overlay');
    if (el) el.classList.add('show');
}

function hideLoading() {
    var el = document.querySelector('.loading-overlay');
    if (el) el.classList.remove('show');
}

// === Apply row status classes after DataTable draw ===
function applyRowColors(tableSelector) {
    $(tableSelector + ' tbody tr').each(function () {
        var statusCell = $(this).find('[data-status]');
        if (statusCell.length) {
            var status = statusCell.data('status');
            $(this).removeClass('row-completed row-overdue row-inprogress row-needsreview row-pending row-cancelled');
            switch (parseInt(status)) {
                case 5: $(this).addClass('row-completed'); break;
                case 4: $(this).addClass('row-cancelled'); break;
                case 3: $(this).addClass('row-needsreview'); break;
                case 2: $(this).addClass('row-inprogress'); break;
                case 1: $(this).addClass('row-pending'); break;
            }
            // Check overdue
            if ($(this).data('overdue') === true || $(this).data('overdue') === 'True') {
                $(this).addClass('row-overdue');
            }
        }
    });
}

// === Notification Module ===
$(document).ready(function () {
    var $badge = $('#notifBadge');
    var $listContainer = $('#notifListContainer');
    var lastKnownCount = 0;

    // If no bell exists (login page), skip
    if ($('#notifDropdownBtn').length === 0) return;

    // Load notifications when dropdown opens (Bootstrap 5 event)
    var dropdownEl = document.getElementById('notifDropdownBtn');
    if (dropdownEl) {
        dropdownEl.addEventListener('shown.bs.dropdown', function () {
            fetchNotifications();
        });
    }

    // Mark all read
    $(document).on('click', '#markAllReadBtn', function (e) {
        e.preventDefault();
        e.stopPropagation();
        $.post('/Notification/MarkAllRead', function () {
            $badge.text('0').hide();
            $listContainer.find('.notif-unread').removeClass('notif-unread');
        });
    });

    // Click notification → mark read (link navigates naturally)
    $(document).on('click', '.notif-link', function () {
        var nid = $(this).data('nid');
        if (nid) $.post('/Notification/MarkRead', { id: nid });
    });

    // Fetch count on load + poll every 10s
    fetchCount(false);
    setInterval(function () { fetchCount(true); }, 10000);

    function fetchCount(showToast) {
        $.ajax({
            url: '/Notification/GetCount',
            type: 'GET',
            dataType: 'json',
            success: function (res) {
                var count = (res && res.count) ? res.count : 0;
                if (count > 0) {
                    $badge.text(count).show();
                } else {
                    $badge.text('0').hide();
                }
                if (showToast && count > lastKnownCount && count > 0 && typeof toastr !== 'undefined') {
                    toastr.info('You have a new notification!', '', { timeOut: 5000 });
                }
                lastKnownCount = count;
            },
            error: function () {
                // Silently fail
            }
        });
    }

    function fetchNotifications() {
        $listContainer.html('<div style="text-align:center;padding:20px;"><i class="fas fa-spinner fa-spin"></i></div>');
        $.ajax({
            url: '/Notification/GetAll',
            type: 'GET',
            dataType: 'json',
            success: function (data) {
                if (!data || data.length === 0) {
                    $listContainer.html('<div style="text-align:center;padding:30px;color:#94a3b8;"><i class="fas fa-bell-slash" style="font-size:1.5rem;margin-bottom:8px;display:block;"></i>No notifications</div>');
                    return;
                }
                var html = '';
                for (var i = 0; i < data.length; i++) {
                    var n = data[i];
                    var bgStyle = n.isRead ? '' : 'background:#f0f4ff;border-left:3px solid #3f51b5;';
                    html += '<a href="' + htmlEsc(n.link) + '" class="notif-link d-block text-decoration-none" data-nid="' + n.id + '" style="display:flex !important;gap:10px;padding:10px 14px;border-bottom:1px solid #f1f5f9;color:inherit;' + bgStyle + '">';
                    html += '<div style="width:30px;height:30px;border-radius:50%;background:#e8edfb;display:flex;align-items:center;justify-content:center;flex-shrink:0;"><i class="fas fa-bell" style="font-size:0.7rem;color:#3f51b5;"></i></div>';
                    html += '<div style="flex:1;">';
                    html += '<div style="font-size:0.78rem;color:#1e293b;line-height:1.3;">' + htmlEsc(n.message) + '</div>';
                    html += '<div style="font-size:0.65rem;color:#94a3b8;margin-top:3px;">' + htmlEsc(n.timeAgo) + '</div>';
                    html += '</div></a>';
                }
                $listContainer.html(html);
            },
            error: function (xhr) {
                $listContainer.html('<div style="text-align:center;padding:20px;color:#94a3b8;"><small>No notifications available</small></div>');
            }
        });
    }

    function htmlEsc(s) {
        if (!s) return '';
        return $('<span>').text(s).html();
    }
});
