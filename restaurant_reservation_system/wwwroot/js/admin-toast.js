// Admin Toast Notification System

var AdminToast = {
    container: null,

    init: function () {
        this.container = document.getElementById('adminToastContainer');
    },

    show: function (type, title, customerName, table, date, hour) {
        if (!this.container) this.init();

        var toast = document.createElement('div');

        toast.className = type === 'success' ? 'note' : 'note note-bad';
        toast.innerHTML =
            '<div><b>' + title + '</b><span data-text="name"></span>' +
            '<small>Table <span data-text="table"></span>, <span data-text="date"></span> <span data-text="hour"></span></small></div>' +
            '<button type="button" class="btn-close" aria-label="Close" onclick="this.parentElement.remove()"></button>';

        // The guest types the name, so it must never be read as HTML.
        toast.querySelector('[data-text="name"]').textContent = customerName;
        toast.querySelector('[data-text="table"]').textContent = table;
        toast.querySelector('[data-text="date"]').textContent = date;
        toast.querySelector('[data-text="hour"]').textContent = hour;

        this.container.appendChild(toast);

        // Auto remove after 8 seconds
        setTimeout(function () { toast.remove(); }, 8000);
    },

    newReservation: function (data) {
        var name = data.customerName || 'Customer';
        var table = data.reservationTable || 'N/A';
        var date = data.reservationDate || 'N/A';
        var hour = data.reservationHour || 'N/A';

        this.show('success', 'New Reservation', name, table, date, hour);
    },

    canceledReservation: function (data) {
        var name = data.customerName || data.fullName || 'Customer';
        var table = data.reservationTable || data.tableNumber || 'N/A';
        var date = data.reservationDate || data.date || 'N/A';
        var hour = data.reservationHour || data.hour || 'N/A';

        this.show('error', 'Reservation Canceled', name, table, date, hour);
    }
};

// Initialize on DOM ready
document.addEventListener('DOMContentLoaded', function () {
    AdminToast.init();
});
