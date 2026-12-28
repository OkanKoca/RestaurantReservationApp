// User Notification System - SignalR Client

var UserNotification = {
    connection: null,
    container: null,

    init: function () {
        this.createContainer();
        this.connect();
    },

    createContainer: function () {
        // Toast container oluştur (sağ üst)
        this.container = document.createElement('div');
        this.container.id = 'userNotificationContainer';
        this.container.className = 'notes notes-top';
        this.container.setAttribute('role', 'status');
        document.body.appendChild(this.container);
    },

    connect: function () {
        var self = this;

        this.connection = new signalR.HubConnectionBuilder()
            .withUrl("https://localhost:7284/userNotificationHub", { accessTokenFactory: getHubToken })
            .withAutomaticReconnect()
            .build();

        // Rezervasyon durumu değiştiğinde
        this.connection.on("ReservationStatusChanged", function (data) {
            console.log("Reservation status changed:", data);
            self.showStatusNotification(data);
        });

        // Bağlantıyı başlat
        this.connection.start()
            .then(function () {
                console.log("UserNotificationHub connected");
            })
            .catch(function (err) {
                console.error("UserNotificationHub connection error:", err);
            });

        // Bağlantı kesildiğinde
        this.connection.onclose(function () {
            console.log("UserNotificationHub disconnected");
        });

        // Yeniden bağlandığında
        this.connection.onreconnected(function () {
            console.log("UserNotificationHub reconnected");
        });
    },

    showStatusNotification: function (data) {
        var isConfirmed = data.newStatus === 'Confirmed';
        var title = isConfirmed ? 'Rezervasyon Onay' : 'Rezervasyon Beklemede';

        this.showToast(isConfirmed, title, data.message, data.reservationDate, data.reservationHour);
    },

    showToast: function (isConfirmed, title, message, date, hour) {
        var toast = document.createElement('div');
        toast.className = isConfirmed ? 'note' : 'note note-wait';
        toast.innerHTML =
            '<div><b>' + title + '</b><span data-text="message"></span>' +
            '<small><span data-text="date"></span> <span data-text="hour"></span></small></div>' +
            '<button type="button" class="btn-close" aria-label="Close" onclick="this.parentElement.remove()"></button>';

        toast.querySelector('[data-text="message"]').textContent = message;
        toast.querySelector('[data-text="date"]').textContent = date;
        toast.querySelector('[data-text="hour"]').textContent = hour;

        this.container.appendChild(toast);

        // 10 saniye sonra otomatik kapat
        setTimeout(function () { toast.remove(); }, 10000);
    },

    disconnect: function () {
        if (this.connection) {
            this.connection.stop();
        }
    }
};
